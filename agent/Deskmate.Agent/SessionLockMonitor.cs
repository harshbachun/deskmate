using System.Runtime.InteropServices;

namespace Deskmate.Agent;

/// <summary>
/// Follows the computer's lock (macOS console session; Windows lock, sleep and resume) while the option is enabled:
/// the phone screen sleeps when the computer locks or sleeps, and wakes with the panel when it is unlocked.
/// </summary>
public sealed class SessionLockMonitor(ConfigStore cfg, AdbReverse adb, ILogger<SessionLockMonitor> log) : BackgroundService
{
    private readonly SemaphoreSlim _changed = new(0, 1);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
#if WINDOWS
        WindowsSessionLock.Start(log);
        WindowsSessionLock.Changed += Wake;
        // Windows suspends right after this event returns, so the phones are put to sleep here, with a short limit
        WindowsSessionLock.Suspending += () =>
        {
            if (!cfg.Get().Display.FollowComputerLock) return;
            try { adb.SyncSessionAsync(CancellationToken.None).Wait(TimeSpan.FromSeconds(3)); }
            catch (Exception ex) { log.LogWarning("Could not sleep the phone before the computer slept: {Msg}", ex.Message); }
        };
#endif
        var warned = false;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (cfg.Get().Display.FollowComputerLock && SessionLock.Supported)
                {
                    var available = await adb.SyncSessionAsync(ct);
                    if (!available && !warned)
                    {
                        log.LogWarning(OperatingSystem.IsMacOS() ? "Lock sync is unavailable; start the agent in the macOS GUI session"
                            : "Lock sync is unavailable");
                    }
                    warned = !available;
                }
                else
                {
                    await adb.ResetSessionAsync(ct);
                    warned = false;
                }
                // a lock, unlock or resume event answers at once; the poll is the fallback
                await _changed.WaitAsync(TimeSpan.FromSeconds(1), ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex)
            {
                log.LogWarning(ex, "Could not follow the computer lock");
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
            }
        }
    }

    private void Wake()
    {
        try { _changed.Release(); } catch (SemaphoreFullException) { }
    }
}

/// <summary>The computer's lock state on the platforms that can report it; null where it is unknown.</summary>
internal static class SessionLock
{
    public static bool Supported => OperatingSystem.IsMacOS() || OperatingSystem.IsWindows();

    public static bool? IsLocked() =>
        OperatingSystem.IsMacOS() ? MacSessionLock.IsLocked()
#if WINDOWS
        : OperatingSystem.IsWindows() ? WindowsSessionLock.IsLocked()
#endif
        : null;
}

#if WINDOWS
/// <summary>
/// Windows lock state: locked from SessionLock until SessionUnlock, and while the computer sleeps. The input desktop
/// check (the lock screen runs on the secure Winlogon desktop, which a normal process can't open) covers the state at
/// start-up and after resume, when Windows may lock the session without a SessionSwitch event reaching us first.
/// </summary>
internal static class WindowsSessionLock
{
    private static volatile bool _locked, _suspended;
    private static int _started;
    public static event Action? Changed;
    public static event Action? Suspending;

    public static void Start(ILogger log)
    {
        if (Interlocked.Exchange(ref _started, 1) == 1) return;
        _locked = InputDesktopLocked();
        Microsoft.Win32.SystemEvents.SessionSwitch += (_, e) =>
        {
            switch (e.Reason)
            {
                case Microsoft.Win32.SessionSwitchReason.SessionLock:
                case Microsoft.Win32.SessionSwitchReason.ConsoleDisconnect:
                    _locked = true; break;
                case Microsoft.Win32.SessionSwitchReason.SessionUnlock:
                    _locked = false; break;
                case Microsoft.Win32.SessionSwitchReason.ConsoleConnect:
                    _locked = InputDesktopLocked(); break; // back from Remote Desktop: the lock screen may be up
                default: return;
            }
            log.LogInformation("computer {State}", _locked ? "locked" : "unlocked");
            Changed?.Invoke();
        };
        Microsoft.Win32.SystemEvents.PowerModeChanged += (_, e) =>
        {
            if (e.Mode == Microsoft.Win32.PowerModes.Suspend)
            {
                _suspended = true;
                log.LogInformation("computer going to sleep");
                Suspending?.Invoke();
            }
            else if (e.Mode == Microsoft.Win32.PowerModes.Resume)
            {
                _suspended = false;
                _locked = InputDesktopLocked(); // "sign in on wake" shows the lock screen: the phone stays asleep until unlock
                log.LogInformation("computer resumed ({State})", _locked ? "locked" : "unlocked");
                Changed?.Invoke();
            }
        };
    }

    public static bool? IsLocked() => _started == 0 ? InputDesktopLocked() : _locked || _suspended;

    /// <summary>True while the lock screen (or UAC's secure desktop) has the input: the user's desktop can't be opened.</summary>
    private static bool InputDesktopLocked()
    {
        var desk = OpenInputDesktop(0, false, 0x0100 /* DESKTOP_SWITCHDESKTOP */);
        if (desk == IntPtr.Zero) return true;
        CloseDesktop(desk);
        return false;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")]
    private static extern bool CloseDesktop(IntPtr desktop);
}
#endif

/// <summary>Reads the caller's window-server session. An absent lock key means unlocked.</summary>
internal static class MacSessionLock
{
    public static bool? IsLocked()
    {
        if (!OperatingSystem.IsMacOS()) return null;
        var session = CGSessionCopyCurrentDictionary();
        if (session == IntPtr.Zero) return null;
        try
        {
            var onConsole = GetBoolean(session, "kCGSSessionOnConsoleKey");
            var locked = GetBoolean(session, "CGSSessionScreenIsLocked");
            return onConsole == false || locked == true;
        }
        finally { CFRelease(session); }
    }

    private static bool? GetBoolean(IntPtr dictionary, string name)
    {
        var key = CFStringCreateWithCString(IntPtr.Zero, name, 0x08000100); // UTF-8
        if (key == IntPtr.Zero) return null;
        try
        {
            var value = CFDictionaryGetValue(dictionary, key);
            return value == IntPtr.Zero || CFGetTypeID(value) != CFBooleanGetTypeID()
                ? null : CFBooleanGetValue(value) != 0;
        }
        finally { CFRelease(key); }
    }

    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    private static extern IntPtr CGSessionCopyCurrentDictionary();
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation", CharSet = CharSet.Ansi)]
    private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, string text, uint encoding);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern IntPtr CFDictionaryGetValue(IntPtr dictionary, IntPtr key);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern nint CFGetTypeID(IntPtr value);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern nint CFBooleanGetTypeID();
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern byte CFBooleanGetValue(IntPtr value);
    [DllImport("/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation")]
    private static extern void CFRelease(IntPtr value);
}

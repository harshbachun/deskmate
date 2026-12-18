# Changelog

## 1.1.0 (2026-12-18)

- Minecraft Map page and widget: the live world map from the Live Map mod for Minecraft (Fabric), with your position and Xaero's Minimap waypoints, relayed by the agent over the phone's USB or Wi-Fi link. See [docs/MINECRAFT.md](docs/MINECRAFT.md).
- Discord: one shared DeskMate app. Friends no longer make their own Discord application; they get added as testers, turn on **Connect to Discord** and click Authorize. The DeskMate app's ID and secret are built in (the secret only at release build time, from the signing folder).
- Discord login asks only for `rpc` and `rpc.notifications.read`: Discord rejects the voice scopes by name for new apps but still grants them.
- Discord settings card shows the connection state; your own app (ID, optional secret) moved under Advanced.
- USB: the agent reacts the moment a phone is plugged in, unplugged or allowed (`adb track-devices`), instead of on the next 4 s check.
- A second device without the app (a tablet) is logged once, not every few seconds.
- Follow the computer lock now works on Windows too: the phone sleeps when the PC locks or sleeps and wakes when it's unlocked.
- Downloads that stop receiving data are given up after 60 s, and the half-downloaded file is removed.
- Update now says why nothing happened (no phone on USB, or not the installed copy).
- The settings page never receives the Discord client secret, OBS password or Home Assistant token; saving with the field empty keeps the saved one.
- Stopping the agent is no longer reported as a Discord error.
- Settings page redesigned in Material 3: navigation rail (a bottom bar in narrow windows), M3 colours from DeskMate teal in light and dark, outlined fields with floating labels, M3 switches, checkboxes, segmented buttons, dialogs and snackbars; Shortcuts shows the keys and the editor side by side.
- Settings page is lighter: background checks pause while the tab is hidden or the section is closed, the Advanced JSON is only rebuilt while you look at it, the icon is cached, and the browser no longer shows a stale page after an update.
- Home: the connection is now just an icon (USB or Wi-Fi), green when connected, amber while connecting, red when the PC can't be reached.
- VALORANT page: no longer stops updating for good when Windows audio hangs while reading the mic; the mute key gives up after 6 s instead of staying busy.
- Discord page: stays open while you're in a voice channel (automatic page switches wait until you leave the call, except VALORANT starting, which still opens its page).
- Discord call: people pop in and slide over as they join or leave, a green ring and sound wave show who is talking, mute / deafen flip instantly, and Leave grows in only while you're in a call.

## 1.0.2 (2026-11-27)

- VALORANT page built in; turn it off in your pages if you don't play
- Save clip works with any clip app (Xbox Game Bar, Medal, NVIDIA, AMD, OBS, custom, off)
- USB reconnects by itself when adb hangs
- Numbers in JetBrains Mono
- New rounded app icon

## 1.0.1 (2026-11-26)

- VALORANT match card: map image background, new logo, red border in a match
- VALORANT page stays open while the game runs

## 1.0.0 (2026-11-26)

First release of DeskMate, based on PhoneBox 0.9.24.

- One download: DeskmateAgent.exe installs itself, and carries the phone app, adb and the PawnIO sensor driver.
- CPU temperature through a built-in sensor reader (one admin prompt to set up); no LibreHardwareMonitor needed.
- Discord page with voice controls and favourite servers; AI quota bars; VALORANT page; red Mute LED on the Shortcuts page.
- Windows only. No auto-updates from the internet: a new exe updates the PC and then the phone over USB.

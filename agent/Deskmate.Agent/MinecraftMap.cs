using System.Net;

namespace Deskmate.Agent;

/// <summary>
/// Minecraft Map widget: relays the Live Map mod's viewer (a Fabric mod that serves the world map on
/// http://127.0.0.1:8686 while the game runs) to the phone as /api/minecraft/*. The phone reaches it over the link it
/// already uses (USB or paired Wi-Fi), so nothing else on the network needs to reach the game.
/// Only GET, only to the loopback address and the one port, and only the viewer's own paths: it is not a general proxy.
/// </summary>
public static class MinecraftMap
{
    public const int Port = 8686;
    private const int MaxBytes = 8 * 1024 * 1024;

    private static readonly HttpClient Client = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        UseProxy = false,
        ConnectTimeout = TimeSpan.FromSeconds(2),
    })
    { Timeout = TimeSpan.FromSeconds(8), BaseAddress = new Uri($"http://127.0.0.1:{Port}/") };

    /// <summary>The viewer's paths: its page, its manifest, the state poll and the map tiles.</summary>
    internal static bool Allowed(string rest) =>
        rest is "" or "index.html" or "manifest.json" or "api/state" or "tile";

    public static void MapMinecraftMap(this WebApplication app)
    {
        app.MapGet("/api/minecraft/{**rest}", async (string? rest, HttpContext ctx, CancellationToken ct) =>
        {
            rest ??= "";
            if (!Allowed(rest)) return Results.NotFound();
            var url = rest + ctx.Request.QueryString.Value;
            try
            {
                using var res = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                if (res.Content.Headers.ContentLength > MaxBytes) return Results.StatusCode(StatusCodes.Status502BadGateway);
                var body = await res.Content.ReadAsByteArrayAsync(ct);
                if (body.Length > MaxBytes) return Results.StatusCode(StatusCodes.Status502BadGateway);
                ctx.Response.Headers.CacheControl = "no-store";
                var type = res.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
                return res.StatusCode == HttpStatusCode.OK ? Results.Bytes(body, type) : Results.StatusCode((int)res.StatusCode);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return Results.StatusCode(StatusCodes.Status504GatewayTimeout);
            }
            catch (HttpRequestException)
            {
                // Minecraft (or the Live Map mod) is not running
                return Results.Json(new { error = "Live Map is not running" }, statusCode: StatusCodes.Status503ServiceUnavailable);
            }
        });
    }
}

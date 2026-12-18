using System.Text.Json;
using System.Text.Json.Nodes;

namespace Deskmate.Agent;

/// <summary>
/// Secrets the settings API never sends back (Discord client secret, OBS password, Home Assistant token). GET leaves
/// them out and names the ones that are set in the X-Secrets-Set header; a PUT that leaves one out or empty keeps the
/// stored value, so the settings page (or a script) can save without ever having seen it.
/// </summary>
internal static class SettingsSecrets
{
    private static readonly (string Section, string Key, Func<AgentConfig, string?> Stored)[] Fields =
    [
        ("discord", "clientSecret", c => c.Discord.ClientSecret),
        ("obs", "password", c => c.Obs.Password),
        ("homeAssistant", "token", c => c.HomeAssistant.Token),
    ];

    private static readonly JsonDocumentOptions ParseOpts = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    /// <summary>The settings JSON without its secrets; <paramref name="set"/> lists the ones that have a value ("discord.clientSecret").</summary>
    public static string Redact(AgentConfig config, out List<string> set)
    {
        var root = JsonSerializer.SerializeToNode(config, ConfigStore.WriteOpts)!.AsObject();
        set = [];
        foreach (var (section, key, stored) in Fields)
        {
            if (string.IsNullOrEmpty(stored(config))) continue;
            set.Add($"{section}.{key}");
            if (root[section] is JsonObject o) o.Remove(key);
        }
        return root.ToJsonString(ConfigStore.WriteOpts);
    }

    /// <summary>Puts the stored secret back wherever the saved settings leave it out, null or empty.</summary>
    public static string KeepStored(string body, AgentConfig current)
    {
        JsonObject root;
        try { if (JsonNode.Parse(body, documentOptions: ParseOpts) is JsonObject o) root = o; else return body; }
        catch (JsonException) { return body; } // not JSON: the save reports it
        var changed = false;
        foreach (var (section, key, stored) in Fields)
        {
            var value = stored(current);
            if (string.IsNullOrEmpty(value)) continue;
            // a section the save leaves out entirely is not touched (the settings reader is case-insensitive, so is this)
            if (Find(root, section) is not JsonObject sec) continue;
            var name = Find(sec, key) is null ? key : sec.First(p => p.Key.Equals(key, StringComparison.OrdinalIgnoreCase)).Key;
            var incoming = sec[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
            if (!string.IsNullOrEmpty(incoming)) continue; // a new secret was typed in
            sec[name] = value;
            changed = true;
        }
        return changed ? root.ToJsonString(ConfigStore.WriteOpts) : body;
    }

    private static JsonNode? Find(JsonObject o, string name) =>
        o.FirstOrDefault(p => p.Key.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
}

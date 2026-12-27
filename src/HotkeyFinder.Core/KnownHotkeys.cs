using System.Reflection;
using System.Text.Json;

namespace HotkeyFinder.Core;

/// <summary>A documented default: who uses a combination and where that is written.</summary>
public sealed record KnownHotkey(Hotkey Hotkey, string Owner, string Action, string Source, string? Process);

public static class KnownHotkeys
{
    private sealed class Entry
    {
        public string Keys { get; set; } = "";
        public string Owner { get; set; } = "";
        public string Action { get; set; } = "";
        public string Source { get; set; } = "";
        public string? Process { get; set; }
    }

    /// <summary>Loads the list shipped inside the program (known-hotkeys.json).</summary>
    public static IReadOnlyList<KnownHotkey> LoadBuiltIn()
    {
        using var s = typeof(KnownHotkeys).Assembly.GetManifestResourceStream("known-hotkeys.json")
                      ?? throw new InvalidOperationException("known-hotkeys.json is missing from the build.");
        using var r = new StreamReader(s);
        return Parse(r.ReadToEnd());
    }

    /// <summary>
    /// Parses the list. "{0-9}" in Keys expands to ten entries, one per number key.
    /// Throws with the bad entry named, so a wrong line in a pull request fails the tests.
    /// </summary>
    public static IReadOnlyList<KnownHotkey> Parse(string json)
    {
        var entries = JsonSerializer.Deserialize<List<Entry>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip })
                      ?? new List<Entry>();
        var list = new List<KnownHotkey>();
        foreach (var e in entries)
        {
            if (string.IsNullOrWhiteSpace(e.Owner) || string.IsNullOrWhiteSpace(e.Source))
                throw new FormatException($"Entry '{e.Keys}' needs an Owner and a Source.");
            if (!e.Source.StartsWith("https://", StringComparison.Ordinal))
                throw new FormatException($"Entry '{e.Keys}': Source must be an https link to where the default is documented.");
            var keyTexts = e.Keys.Contains("{0-9}") ? Enumerable.Range(0, 10).Select(n => e.Keys.Replace("{0-9}", n.ToString())) : new[] { e.Keys };
            foreach (var k in keyTexts)
            {
                if (!Hotkey.TryParse(k, out var h, out var err)) throw new FormatException($"Entry '{e.Keys}': {err}");
                list.Add(new KnownHotkey(h, e.Owner, e.Action, e.Source, string.IsNullOrWhiteSpace(e.Process) ? null : e.Process));
            }
        }
        return list;
    }
}

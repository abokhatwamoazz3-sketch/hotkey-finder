namespace HotkeyFinder.Core;

/// <summary>What RegisterHotKey said when the program tried to take the combination.</summary>
public enum ProbeState { NotTested, Free, Taken, Error }

/// <summary>How sure an owner is.</summary>
public enum OwnerKind
{
    /// <summary>A .lnk file has this shortcut key: Explorer holds the hotkey for it.</summary>
    ShortcutFile,
    /// <summary>Windows itself uses it (documented by Microsoft).</summary>
    Windows,
    /// <summary>An app's documented default, and that app is running now.</summary>
    RunningApp,
}

public sealed record Owner(string Name, string Action, OwnerKind Kind, string Source);

public sealed record Row(Hotkey Hotkey, ProbeState State, IReadOnlyList<Owner> Owners)
{
    public string Combo => Hotkey.ToString();

    /// <summary>One line a person can read.</summary>
    public string Summary
    {
        get
        {
            if (Owners.Count > 0) return string.Join("; ", Owners.Select(o => o.Action.Length > 0 ? $"{o.Name} ({o.Action})" : o.Name));
            return State switch
            {
                ProbeState.Taken => "Taken, owner unknown",
                ProbeState.Free => "Free",
                ProbeState.Error => "Could not test",
                _ => "Not tested",
            };
        }
    }

    /// <summary>Where the answer comes from.</summary>
    public string Evidence
    {
        get
        {
            var parts = new List<string>();
            if (State == ProbeState.Taken) parts.Add("another program holds it (RegisterHotKey refused)");
            if (State == ProbeState.Free && Owners.Count > 0) parts.Add("no program holds it through RegisterHotKey");
            foreach (var o in Owners)
            {
                parts.Add(o.Kind switch
                {
                    OwnerKind.ShortcutFile => "shortcut key on " + o.Source,
                    OwnerKind.Windows => "Windows default, " + o.Source,
                    _ => "documented default of a running app, " + o.Source,
                });
            }
            return string.Join("; ", parts);
        }
    }
}

public static class Finder
{
    /// <summary>
    /// Joins the probe results with everything that can name an owner.
    /// A documented app default only counts when that app is running, because
    /// otherwise it cannot be holding the combination.
    /// </summary>
    public static IReadOnlyList<Row> Analyze(
        IReadOnlyDictionary<Hotkey, ProbeState> probes,
        IEnumerable<KnownHotkey> known,
        IEnumerable<LinkHotkey> links,
        IEnumerable<string> runningProcesses,
        bool includeFree = false)
    {
        var running = new HashSet<string>(runningProcesses.Select(NormalizeProcess), StringComparer.OrdinalIgnoreCase);
        var owners = new Dictionary<Hotkey, List<Owner>>();

        void AddOwner(Hotkey h, Owner o)
        {
            if (!owners.TryGetValue(h, out var l)) owners[h] = l = new List<Owner>();
            if (!l.Contains(o)) l.Add(o);
        }

        foreach (var l in links)
            AddOwner(l.Hotkey, new Owner(Path.GetFileNameWithoutExtension(l.LinkPath.Replace('\\', '/')), "opens " + l.Target, OwnerKind.ShortcutFile, l.LinkPath));

        foreach (var k in known)
        {
            if (k.Process == null) AddOwner(k.Hotkey, new Owner(k.Owner, k.Action, OwnerKind.Windows, k.Source));
            else if (running.Contains(NormalizeProcess(k.Process))) AddOwner(k.Hotkey, new Owner(k.Owner, k.Action, OwnerKind.RunningApp, k.Source));
        }

        var keys = new HashSet<Hotkey>(probes.Keys);
        keys.UnionWith(owners.Keys);
        var rows = new List<Row>();
        foreach (var h in keys)
        {
            var state = probes.TryGetValue(h, out var s) ? s : ProbeState.NotTested;
            var o = owners.TryGetValue(h, out var ol) ? (IReadOnlyList<Owner>)ol : Array.Empty<Owner>();
            if (!includeFree && o.Count == 0 && state != ProbeState.Taken) continue;
            rows.Add(new Row(h, state, o));
        }
        return rows
            .OrderBy(r => r.State == ProbeState.Taken && r.Owners.Count == 0 ? 0 : 1)
            .ThenBy(r => r.Owners.Count == 0 ? 0 : (int)r.Owners.Min(x => x.Kind) + 1)
            .ThenBy(r => r.Combo, StringComparer.Ordinal)
            .ToList();
    }

    public static string NormalizeProcess(string name)
    {
        var n = name.Trim();
        if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n[..^4];
        return n;
    }

    /// <summary>Rows whose combination, owner or evidence contains the text (case ignored).</summary>
    public static IEnumerable<Row> Filter(IEnumerable<Row> rows, string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return rows;
        var t = text.Trim();
        // A typed combination like "ctrl+alt+k" matches regardless of the order of its modifiers.
        if (Hotkey.TryParse(t, out var h, out _) && t.Contains('+'))
            return rows.Where(r => r.Hotkey == h);
        return rows.Where(r => r.Combo.Contains(t, StringComparison.OrdinalIgnoreCase)
                            || r.Summary.Contains(t, StringComparison.OrdinalIgnoreCase)
                            || r.Evidence.Contains(t, StringComparison.OrdinalIgnoreCase));
    }

    public static string ToText(IEnumerable<Row> rows, DateTime when, string windowsVersion)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("hotkey-finder report");
        sb.AppendLine($"Made {when:yyyy-MM-dd HH:mm} on {windowsVersion}");
        sb.AppendLine("'Taken, owner unknown' means a program holds the combination, but Windows does not say which one.");
        sb.AppendLine();
        foreach (var r in rows)
        {
            sb.AppendLine($"{r.Combo,-28} {r.Summary}");
            sb.AppendLine($"{"",-28} {r.Evidence}");
        }
        return sb.ToString();
    }
}

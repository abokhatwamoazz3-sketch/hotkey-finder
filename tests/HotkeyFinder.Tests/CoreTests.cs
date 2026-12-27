using HotkeyFinder.Core;
using Xunit;

namespace HotkeyFinder.Tests;

public class HotkeyTests
{
    [Theory]
    [InlineData("Ctrl+Alt+K", "Ctrl+Alt+K")]
    [InlineData("alt+ctrl+k", "Ctrl+Alt+K")]
    [InlineData("Windows key+Shift+S", "Win+Shift+S")]
    [InlineData("Win+Ctrl+Shift+Left", "Win+Ctrl+Shift+Left")]
    [InlineData("Ctrl++", "Ctrl+=")]
    [InlineData("Win+Plus", "Win+=")]
    [InlineData("PrtScn", "PrintScreen")]
    [InlineData("Ctrl+Shift+F12", "Ctrl+Shift+F12")]
    [InlineData("Win+.", "Win+.")]
    public void Parses_and_formats(string input, string expected)
    {
        Assert.Equal(expected, Hotkey.Parse(input).ToString());
    }

    [Fact]
    public void Question_mark_means_shift_slash()
    {
        Assert.Equal(Hotkey.Parse("Win+Shift+/"), Hotkey.Parse("Win+?"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Ctrl+Alt")]
    [InlineData("Ctrl+Banana")]
    [InlineData("Hyper+K")]
    public void Rejects_bad_text(string input)
    {
        Assert.False(Hotkey.TryParse(input, out _, out var error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Round_trips_every_catalog_combo()
    {
        foreach (var h in ComboCatalog.All())
            Assert.Equal(h, Hotkey.Parse(h.ToString()));
    }
}

public class ShortcutFileTests
{
    [Fact]
    public void Decodes_shell_link_hotkey_word()
    {
        // Ctrl+Alt+P: high byte HOTKEYF_CONTROL|HOTKEYF_ALT = 0x06, low byte 'P'.
        Assert.Equal(Hotkey.Parse("Ctrl+Alt+P"), ShellLinkHotkey.Decode(0x0650));
        Assert.Null(ShellLinkHotkey.Decode(0x0600));
        Assert.Equal((ushort)0x0650, ShellLinkHotkey.Encode(Hotkey.Parse("Ctrl+Alt+P")));
    }

    [Fact]
    public void Reads_hotkey_from_lnk_header()
    {
        var bytes = LnkFile.BuildHeader(ShellLinkHotkey.Encode(Hotkey.Parse("Ctrl+Alt+Shift+F5")));
        Assert.Equal(76, bytes.Length);
        Assert.Equal(Hotkey.Parse("Ctrl+Alt+Shift+F5"), LnkFile.ReadHotkey(bytes));
    }

    [Fact]
    public void Ignores_files_that_are_not_shortcuts()
    {
        var bytes = LnkFile.BuildHeader(0x0650);
        bytes[5] ^= 0xFF; // break the CLSID
        Assert.Null(LnkFile.ReadHotkey(bytes));
        Assert.Null(LnkFile.ReadHotkey(new byte[10]));
        Assert.Null(LnkFile.ReadHotkey(LnkFile.BuildHeader(0)));
    }

    [Fact]
    public void Reads_from_a_file_on_disk()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".lnk");
        var bytes = LnkFile.BuildHeader(0x0350).Concat(new byte[40]).ToArray();
        File.WriteAllBytes(path, bytes);
        try { Assert.Equal(Hotkey.Parse("Ctrl+Shift+P"), LnkFile.ReadHotkey(path)); }
        finally { File.Delete(path); }
    }
}

public class KnownHotkeyTests
{
    [Fact]
    public void Built_in_list_loads_and_every_entry_has_a_source()
    {
        var list = KnownHotkeys.LoadBuiltIn();
        Assert.True(list.Count > 100);
        Assert.All(list, k => Assert.StartsWith("https://", k.Source));
        Assert.Contains(list, k => k.Hotkey == Hotkey.Parse("Win+Shift+S") && k.Owner == "Windows");
        Assert.Contains(list, k => k.Hotkey == Hotkey.Parse("Alt+Space") && k.Process == "PowerToys");
    }

    [Fact]
    public void Number_ranges_expand_to_ten_keys()
    {
        var list = KnownHotkeys.Parse("""[{"keys":"Win+Alt+{0-9}","owner":"Windows","action":"x","source":"https://example.com"}]""");
        Assert.Equal(10, list.Count);
        Assert.Contains(list, k => k.Hotkey == Hotkey.Parse("Win+Alt+7"));
    }

    [Theory]
    [InlineData("""[{"keys":"Win+Banana","owner":"X","action":"x","source":"https://example.com"}]""")]
    [InlineData("""[{"keys":"Win+K","owner":"X","action":"x","source":"http://example.com"}]""")]
    [InlineData("""[{"keys":"Win+K","owner":"","action":"x","source":"https://example.com"}]""")]
    public void Bad_entries_fail_loudly(string json)
    {
        Assert.Throws<FormatException>(() => KnownHotkeys.Parse(json));
    }
}

public class FinderTests
{
    private static readonly Hotkey CtrlAltK = Hotkey.Parse("Ctrl+Alt+K");
    private static readonly Hotkey CtrlAltP = Hotkey.Parse("Ctrl+Alt+P");
    private static readonly Hotkey AltSpace = Hotkey.Parse("Alt+Space");
    private static readonly Hotkey WinL = Hotkey.Parse("Win+L");

    private static IReadOnlyList<Row> Run(IEnumerable<string> running, bool includeFree = false)
    {
        var probes = new Dictionary<Hotkey, ProbeState>
        {
            [CtrlAltK] = ProbeState.Taken,
            [CtrlAltP] = ProbeState.Taken,
            [AltSpace] = ProbeState.Taken,
            [WinL] = ProbeState.Free,
            [Hotkey.Parse("Ctrl+Alt+Z")] = ProbeState.Free,
        };
        var known = new[]
        {
            new KnownHotkey(AltSpace, "PowerToys", "PowerToys Run", "https://example.com/run", "PowerToys"),
            new KnownHotkey(WinL, "Windows", "lock the PC", "https://example.com/win", null),
        };
        var links = new[] { new LinkHotkey(CtrlAltP, @"C:\Users\Sam\Desktop\Paint Tool.lnk", @"C:\Apps\paint.exe") };
        return Finder.Analyze(probes, known, links, running, includeFree);
    }

    [Fact]
    public void Unknown_owner_is_said_plainly_and_listed_first()
    {
        var rows = Run(new[] { "explorer" });
        var unknown = rows.TakeWhile(r => r.Summary == "Taken, owner unknown").ToList();
        Assert.Contains(unknown, r => r.Hotkey == CtrlAltK);
        Assert.Equal(rows.Count(r => r.Summary == "Taken, owner unknown"), unknown.Count);
        Assert.Contains("RegisterHotKey refused", unknown[0].Evidence);
    }

    [Fact]
    public void Shortcut_file_names_its_owner()
    {
        var row = Run(new[] { "explorer" }).Single(r => r.Hotkey == CtrlAltP);
        Assert.Contains("Paint Tool", row.Summary);
        Assert.Contains(@"C:\Users\Sam\Desktop\Paint Tool.lnk", row.Evidence);
    }

    [Fact]
    public void App_default_counts_only_while_the_app_runs()
    {
        var notRunning = Run(new[] { "explorer" }).Single(r => r.Hotkey == AltSpace);
        Assert.Equal("Taken, owner unknown", notRunning.Summary);
        var running = Run(new[] { "explorer", "PowerToys.exe" }).Single(r => r.Hotkey == AltSpace);
        Assert.Contains("PowerToys", running.Summary);
        Assert.Equal(OwnerKind.RunningApp, running.Owners[0].Kind);
    }

    [Fact]
    public void Windows_default_shows_even_when_the_hotkey_system_says_free()
    {
        var row = Run(Array.Empty<string>()).Single(r => r.Hotkey == WinL);
        Assert.Equal(ProbeState.Free, row.State);
        Assert.Contains("Windows", row.Summary);
        Assert.Contains("no program holds it through RegisterHotKey", row.Evidence);
    }

    [Fact]
    public void Free_combos_without_owners_are_hidden_unless_asked()
    {
        Assert.DoesNotContain(Run(Array.Empty<string>()), r => r.Combo == "Ctrl+Alt+Z");
        Assert.Contains(Run(Array.Empty<string>(), includeFree: true), r => r.Combo == "Ctrl+Alt+Z");
    }

    [Fact]
    public void Search_matches_combos_in_any_modifier_order_and_names()
    {
        var rows = Run(new[] { "PowerToys" });
        Assert.Single(Finder.Filter(rows, "alt+ctrl+k"));
        Assert.Single(Finder.Filter(rows, "powertoys"));
        Assert.Equal(rows.Count, Finder.Filter(rows, "  ").Count());
    }

    [Fact]
    public void Text_report_has_every_row()
    {
        var rows = Run(new[] { "PowerToys" });
        var text = Finder.ToText(rows, new DateTime(2026, 1, 2, 3, 4, 0), "Windows 11");
        Assert.Contains("Made 2026-01-02 03:04 on Windows 11", text);
        foreach (var r in rows) Assert.Contains(r.Combo, text);
    }
}

public class CatalogTests
{
    [Fact]
    public void Catalog_has_no_duplicates_and_skips_app_menu_keys()
    {
        var all = ComboCatalog.All();
        Assert.Equal(all.Count, all.Distinct().Count());
        Assert.Contains(Hotkey.Parse("Ctrl+Alt+K"), all);
        Assert.Contains(Hotkey.Parse("Alt+Space"), all);
        Assert.Contains(Hotkey.Parse("PrintScreen"), all);
        Assert.DoesNotContain(Hotkey.Parse("Alt+F"), all);
        Assert.DoesNotContain(Hotkey.Parse("Ctrl+C"), all);
    }
}

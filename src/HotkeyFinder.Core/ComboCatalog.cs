namespace HotkeyFinder.Core;

/// <summary>The key combinations worth testing: the ones apps use as global hotkeys.</summary>
public static class ComboCatalog
{
    public static readonly Mods[] ModifierSets =
    {
        Mods.Ctrl | Mods.Alt, Mods.Ctrl | Mods.Shift, Mods.Alt | Mods.Shift, Mods.Ctrl | Mods.Alt | Mods.Shift,
        Mods.Win, Mods.Win | Mods.Shift, Mods.Win | Mods.Ctrl, Mods.Win | Mods.Alt,
        Mods.Win | Mods.Ctrl | Mods.Shift, Mods.Win | Mods.Alt | Mods.Shift, Mods.Win | Mods.Ctrl | Mods.Alt,
        Mods.Alt, Mods.Ctrl,
    };

    /// <summary>Keys tested with every modifier set.</summary>
    public static IEnumerable<int> MainKeys()
    {
        for (var c = 'A'; c <= 'Z'; c++) yield return c;
        for (var c = '0'; c <= '9'; c++) yield return c;
        for (var i = 1; i <= 12; i++) yield return 0x6F + i;
        foreach (var vk in new[] { 0x20, 0x0D, 0x1B, 0x09, 0x08, 0x25, 0x26, 0x27, 0x28, 0x2C, 0x2D, 0x2E, 0x24, 0x23, 0x21, 0x22, 0x13,
                                   0xBA, 0xBB, 0xBC, 0xBD, 0xBE, 0xBF, 0xC0, 0xDB, 0xDC, 0xDD, 0xDE })
            yield return vk;
    }

    /// <summary>Keys that apps also grab with no modifier at all.</summary>
    public static IEnumerable<int> BareKeys()
    {
        yield return 0x2C; // Print Screen
        yield return 0x13; // Pause
        yield return 0x91; // Scroll Lock
        for (var i = 13; i <= 24; i++) yield return 0x6F + i; // F13-F24
        foreach (var vk in new[] { 0xAD, 0xAE, 0xAF, 0xB0, 0xB1, 0xB2, 0xB3 }) yield return vk; // media keys
    }

    public static IReadOnlyList<Hotkey> All()
    {
        var list = new List<Hotkey>();
        foreach (var m in ModifierSets)
            foreach (var vk in MainKeys())
            {
                // Alt or Ctrl alone with a letter is an app's own menu or command, not a global hotkey: skip the noise.
                if ((m == Mods.Alt || m == Mods.Ctrl) && (vk is >= 'A' and <= 'Z' || vk is >= '0' and <= '9' || vk is >= 0xBA)) continue;
                list.Add(new Hotkey(m, vk));
            }
        foreach (var vk in BareKeys()) list.Add(new Hotkey(Mods.None, vk));
        foreach (var vk in BareKeys()) if (vk != 0x91) list.Add(new Hotkey(Mods.Shift, vk));
        return list.Distinct().ToList();
    }
}

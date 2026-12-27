namespace HotkeyFinder.Core;

/// <summary>
/// The "Shortcut key" of a .lnk file, as IShellLink.GetHotkey returns it:
/// the low byte is the virtual-key code, the high byte holds HOTKEYF_ flags.
/// </summary>
public static class ShellLinkHotkey
{
    private const int HotkeyfShift = 0x01;
    private const int HotkeyfControl = 0x02;
    private const int HotkeyfAlt = 0x04;

    public static Hotkey? Decode(ushort value)
    {
        var vk = value & 0xFF;
        if (vk == 0) return null;
        var flags = value >> 8;
        var mods = Mods.None;
        if ((flags & HotkeyfShift) != 0) mods |= Mods.Shift;
        if ((flags & HotkeyfControl) != 0) mods |= Mods.Ctrl;
        if ((flags & HotkeyfAlt) != 0) mods |= Mods.Alt;
        return new Hotkey(mods, vk);
    }

    public static ushort Encode(Hotkey h)
    {
        var flags = 0;
        if (h.Mods.HasFlag(Mods.Shift)) flags |= HotkeyfShift;
        if (h.Mods.HasFlag(Mods.Ctrl)) flags |= HotkeyfControl;
        if (h.Mods.HasFlag(Mods.Alt)) flags |= HotkeyfAlt;
        return (ushort)((flags << 8) | (h.Vk & 0xFF));
    }
}

/// <summary>A shortcut file that has a shortcut key set.</summary>
public sealed record LinkHotkey(Hotkey Hotkey, string LinkPath, string Target);

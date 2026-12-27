using System.Text;

namespace HotkeyFinder.Core;

/// <summary>Modifier bits, the same values RegisterHotKey uses (MOD_ALT ... MOD_WIN).</summary>
[Flags]
public enum Mods
{
    None = 0,
    Alt = 0x1,
    Ctrl = 0x2,
    Shift = 0x4,
    Win = 0x8,
}

/// <summary>A key combination: modifiers plus one virtual-key code.</summary>
public readonly record struct Hotkey(Mods Mods, int Vk)
{
    public override string ToString() => KeyNames.Format(this);

    public static Hotkey Parse(string text) =>
        TryParse(text, out var h, out var error) ? h : throw new FormatException(error);

    public static bool TryParse(string text, out Hotkey hotkey, out string error) =>
        KeyNames.TryParse(text, out hotkey, out error);
}

/// <summary>Names for virtual-key codes, and parsing of strings like "Win+Shift+S".</summary>
public static class KeyNames
{
    private static readonly Dictionary<int, string> Names = new();
    private static readonly Dictionary<string, int> Lookup = new(StringComparer.OrdinalIgnoreCase);

    static KeyNames()
    {
        for (var c = 'A'; c <= 'Z'; c++) Add(c, c.ToString());
        for (var c = '0'; c <= '9'; c++) Add(c, c.ToString());
        for (var i = 1; i <= 24; i++) Add(0x6F + i, "F" + i);
        Add(0x08, "Backspace"); Add(0x09, "Tab"); Add(0x0D, "Enter", "Return"); Add(0x13, "Pause", "Break");
        Add(0x14, "CapsLock"); Add(0x1B, "Esc", "Escape"); Add(0x20, "Space", "Spacebar");
        Add(0x21, "PageUp", "PgUp"); Add(0x22, "PageDown", "PgDn"); Add(0x23, "End"); Add(0x24, "Home");
        Add(0x25, "Left"); Add(0x26, "Up"); Add(0x27, "Right"); Add(0x28, "Down");
        Add(0x2C, "PrintScreen", "PrtScn", "PrtSc", "Print"); Add(0x2D, "Insert", "Ins"); Add(0x2E, "Delete", "Del");
        Add(0x91, "ScrollLock"); Add(0x90, "NumLock");
        for (var i = 0; i <= 9; i++) Add(0x60 + i, "Num" + i);
        Add(0x6A, "NumMultiply"); Add(0x6B, "NumPlus"); Add(0x6D, "NumMinus"); Add(0x6E, "NumDecimal"); Add(0x6F, "NumDivide");
        Add(0xBA, ";", "Semicolon"); Add(0xBB, "=", "Plus", "Equals", "+"); Add(0xBC, ",", "Comma"); Add(0xBD, "-", "Minus");
        Add(0xBE, ".", "Period"); Add(0xBF, "/", "Slash", "?"); Add(0xC0, "`", "Backtick", "Tilde", "~");
        Add(0xDB, "[", "OpenBracket"); Add(0xDC, "\\", "Backslash"); Add(0xDD, "]", "CloseBracket"); Add(0xDE, "'", "Quote");
        Add(0xAD, "VolumeMute"); Add(0xAE, "VolumeDown"); Add(0xAF, "VolumeUp");
        Add(0xB0, "MediaNext"); Add(0xB1, "MediaPrevious"); Add(0xB2, "MediaStop"); Add(0xB3, "MediaPlayPause");
    }

    private static void Add(int vk, string name, params string[] aliases)
    {
        Names[vk] = name;
        Lookup[name] = vk;
        foreach (var a in aliases) Lookup[a] = vk;
    }

    public static bool IsKnown(int vk) => Names.ContainsKey(vk);

    public static string KeyName(int vk) => Names.TryGetValue(vk, out var n) ? n : $"0x{vk:X2}";

    public static string Format(Hotkey h)
    {
        var sb = new StringBuilder();
        if (h.Mods.HasFlag(Mods.Win)) sb.Append("Win+");
        if (h.Mods.HasFlag(Mods.Ctrl)) sb.Append("Ctrl+");
        if (h.Mods.HasFlag(Mods.Alt)) sb.Append("Alt+");
        if (h.Mods.HasFlag(Mods.Shift)) sb.Append("Shift+");
        sb.Append(KeyName(h.Vk));
        return sb.ToString();
    }

    public static bool TryParse(string? text, out Hotkey hotkey, out string error)
    {
        hotkey = default;
        error = "";
        if (string.IsNullOrWhiteSpace(text)) { error = "Empty key combination."; return false; }
        var s = text.Trim();
        // "Ctrl++" means Ctrl and the plus key.
        var parts = new List<string>();
        var cur = new StringBuilder();
        for (var i = 0; i < s.Length; i++)
        {
            var ch = s[i];
            if (ch == '+' && cur.Length > 0) { parts.Add(cur.ToString().Trim()); cur.Clear(); continue; }
            cur.Append(ch);
        }
        if (cur.Length > 0) parts.Add(cur.ToString().Trim());
        parts.RemoveAll(p => p.Length == 0);
        if (parts.Count == 0) { error = "No key found."; return false; }

        var mods = Mods.None;
        for (var i = 0; i < parts.Count - 1; i++)
        {
            var m = ParseModifier(parts[i]);
            if (m == null) { error = $"'{parts[i]}' is not a modifier (use Win, Ctrl, Alt or Shift)."; return false; }
            mods |= m.Value;
        }
        var last = parts[^1];
        if (ParseModifier(last) != null) { error = "The combination has no key after the modifiers."; return false; }
        if (!Lookup.TryGetValue(last, out var vk))
        {
            if (last.StartsWith("0x", StringComparison.OrdinalIgnoreCase) && int.TryParse(last[2..], System.Globalization.NumberStyles.HexNumber, null, out var raw) && raw > 0 && raw < 0xFF) vk = raw;
            else { error = $"Unknown key '{last}'."; return false; }
        }
        // "?" is Shift+/ on US keyboards.
        if (last == "?") mods |= Mods.Shift;
        if (last == "~") mods |= Mods.Shift;
        hotkey = new Hotkey(mods, vk);
        return true;
    }

    private static Mods? ParseModifier(string p) => p.ToLowerInvariant() switch
    {
        "win" or "windows" or "windows key" or "winkey" or "meta" => Mods.Win,
        "ctrl" or "control" or "ctl" => Mods.Ctrl,
        "alt" => Mods.Alt,
        "shift" => Mods.Shift,
        _ => null,
    };
}

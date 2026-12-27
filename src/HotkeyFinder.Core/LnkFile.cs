namespace HotkeyFinder.Core;

/// <summary>
/// Reads the shortcut key straight from a .lnk file's header, as laid out in
/// Microsoft's [MS-SHLLINK] specification, section 2.1: a 76-byte header with
/// the 2-byte HotKey field at offset 0x40.
/// </summary>
public static class LnkFile
{
    private static readonly byte[] LinkClsid = new Guid("00021401-0000-0000-C000-000000000046").ToByteArray();

    public static Hotkey? ReadHotkey(ReadOnlySpan<byte> data)
    {
        if (data.Length < 0x4C) return null;
        if (BitConverter.ToInt32(data[..4]) != 0x4C) return null;
        if (!data.Slice(4, 16).SequenceEqual(LinkClsid)) return null;
        var value = (ushort)(data[0x40] | (data[0x41] << 8));
        return ShellLinkHotkey.Decode(value);
    }

    public static Hotkey? ReadHotkey(string path)
    {
        var buf = new byte[0x4C];
        using var f = File.OpenRead(path);
        var n = f.Read(buf, 0, buf.Length);
        return n < buf.Length ? null : ReadHotkey(buf);
    }

    /// <summary>Builds a minimal header (for tests and for documentation of the layout).</summary>
    public static byte[] BuildHeader(ushort hotkey)
    {
        var b = new byte[0x4C];
        BitConverter.GetBytes(0x4C).CopyTo(b, 0);
        LinkClsid.CopyTo(b, 4);
        b[0x40] = (byte)(hotkey & 0xFF);
        b[0x41] = (byte)(hotkey >> 8);
        return b;
    }
}

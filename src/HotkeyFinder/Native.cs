using System.Runtime.InteropServices;
using HotkeyFinder.Core;

namespace HotkeyFinder;

/// <summary>Asks Windows whether a combination is free by trying to take it, and gives it back at once.</summary>
internal static class Native
{
    private const uint ModNoRepeat = 0x4000;
    private const int ErrorHotkeyAlreadyRegistered = 1409;
    private const int ProbeId = 0xB000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public static ProbeState Probe(IntPtr window, Hotkey h)
    {
        if (RegisterHotKey(window, ProbeId, (uint)h.Mods | ModNoRepeat, (uint)h.Vk))
        {
            UnregisterHotKey(window, ProbeId);
            return ProbeState.Free;
        }
        return Marshal.GetLastWin32Error() == ErrorHotkeyAlreadyRegistered ? ProbeState.Taken : ProbeState.Error;
    }

    public static Dictionary<Hotkey, ProbeState> ProbeAll(IntPtr window, IEnumerable<Hotkey> combos)
    {
        var d = new Dictionary<Hotkey, ProbeState>();
        foreach (var h in combos) d[h] = Probe(window, h);
        return d;
    }
}

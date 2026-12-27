using HotkeyFinder.Core;

namespace HotkeyFinder;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // HotkeyFinder.exe --report <file> : scan without a window and save the text report.
        if (args.Length == 2 && args[0] == "--report")
        {
            using var host = new Form();
            var rows = Scanner.Run(host.Handle);
            File.WriteAllText(args[1], Finder.ToText(rows, DateTime.Now, Environment.OSVersion.VersionString));
            return 0;
        }
        Application.Run(new MainForm());
        return 0;
    }
}

/// <summary>One full scan: probe every combination, read shortcut files, match running apps.</summary>
internal static class Scanner
{
    public static IReadOnlyList<Row> Run(IntPtr window)
    {
        var probes = Native.ProbeAll(window, ComboCatalog.All());
        var links = ShellLinks.Find();
        var known = KnownHotkeys.LoadBuiltIn();
        var running = System.Diagnostics.Process.GetProcesses().Select(p => { try { return p.ProcessName; } catch { return ""; } });
        return Finder.Analyze(probes, known, links, running);
    }
}

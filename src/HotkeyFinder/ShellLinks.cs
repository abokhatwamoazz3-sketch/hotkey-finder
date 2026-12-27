using System.Runtime.InteropServices;
using System.Text;
using HotkeyFinder.Core;

namespace HotkeyFinder;

/// <summary>
/// Finds shortcut files with a "Shortcut key". Explorer only honours them on
/// Start menu and Desktop shortcuts, so those are the folders searched.
/// </summary>
internal static class ShellLinks
{
    public static IEnumerable<string> Folders()
    {
        yield return Environment.GetFolderPath(Environment.SpecialFolder.StartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        yield return Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
    }

    public static List<LinkHotkey> Find()
    {
        var list = new List<LinkHotkey>();
        var options = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var folder in Folders().Where(f => f.Length > 0 && Directory.Exists(f)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var path in Directory.EnumerateFiles(folder, "*.lnk", options))
            {
                Hotkey? h = null;
                try { h = LnkFile.ReadHotkey(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                if (h == null) continue;
                list.Add(new LinkHotkey(h.Value, path, TargetOf(path)));
            }
        }
        return list;
    }

    private static string TargetOf(string path)
    {
        try
        {
            var link = (IShellLinkW)new ShellLink();
            ((IPersistFile)link).Load(path, 0);
            var sb = new StringBuilder(1024);
            link.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
            var t = sb.ToString();
            return t.Length > 0 ? t : Path.GetFileNameWithoutExtension(path);
        }
        catch (COMException) { return Path.GetFileNameWithoutExtension(path); }
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cch, IntPtr pfd, uint fFlags);
        // Only GetPath is used; the rest of the interface is not declared.
    }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("0000010b-0000-0000-C000-000000000046")]
    private interface IPersistFile
    {
        void GetClassID(out Guid pClassID);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string pszFileName, uint dwMode);
    }
}

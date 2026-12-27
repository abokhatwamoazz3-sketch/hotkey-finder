# hotkey-finder

**Which app took my hotkey?** You press Ctrl+Alt+K and nothing happens, or the wrong app jumps up. hotkey-finder lists every common key combination that a program on your PC is holding, and names the owner wherever Windows lets anyone find it out.

It answers the question behind [PowerToys issue #26722](https://github.com/microsoft/PowerToys/issues/26722) without injecting anything into other programs.

## Download

Get `hotkey-finder-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/hotkey-finder/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe.

## What you get

A searchable list with three columns:

| Combination | Who uses it | How we know |
|---|---|---|
| Ctrl+Alt+K | Taken, owner unknown | another program holds it (RegisterHotKey refused) |
| Ctrl+Alt+P | Paint Tool (opens C:\Apps\paint.exe) | another program holds it (RegisterHotKey refused); shortcut key on C:\Users\Sam\Desktop\Paint Tool.lnk |
| Alt+Space | PowerToys (PowerToys Run) | another program holds it (RegisterHotKey refused); documented default of a running app, learn.microsoft.com/... |
| Win+L | Windows (lock the PC) | no program holds it through RegisterHotKey; Windows default, support.microsoft.com/... |

(Example rows from the test data, not a real PC.)

- **Search** by combination in any order (`alt+ctrl+k`) or by app name.
- **Test one combination** before you pick it for your own app or macro.
- **Save report** writes the list to a text file you can paste into a bug report.

## How it finds out

1. **Is it taken?** For about 1,000 combinations, it asks Windows to register the hotkey for itself and gives it back at once. If Windows refuses with "already registered", some program holds it. This is the only reliable test, and it changes nothing.
2. **Who has it?** Windows does not tell which program registered a hotkey, so the owner comes from three places, each shown with its source:
   - **Shortcut files.** A shortcut on the Desktop or in the Start menu can have a "Shortcut key" (right-click, Properties). Explorer holds those keys. They are read straight from the .lnk file header ([MS-SHLLINK] section 2.1).
   - **Windows' own shortcuts**, from [Microsoft's list](https://support.microsoft.com/en-us/help/12445/windows-keyboard-shortcuts).
   - **Documented defaults of apps that are running now**, for example PowerToys. Each entry in [`known-hotkeys.json`](src/HotkeyFinder.Core/known-hotkeys.json) links to the app's own documentation. An app that is not running cannot be holding a key, so it is not named.

## What it cannot do

Be clear about these before you trust a result:

- **"Taken, owner unknown"** is the honest answer for many combinations. Windows has no public way to ask which program registered a hotkey. Finding that out needs code injected into every process, which this tool will not do. The usual way forward: close apps one by one (tray icons first) and press **Scan again**.
- **Keyboard hooks are invisible.** Some programs (AutoHotkey scripts, game overlays, some macro tools) watch the keyboard with a hook instead of registering a hotkey. Those combinations show as free.
- **Windows' own shortcuts** (Win+L, Win+E and many more) mostly do not go through the hotkey system, so the test says free. They are listed from Microsoft's documentation instead.
- An app default may have been changed by you in that app's settings. Those rows say "documented default of a running app", not "proven".

## Install and run

No installer. Needs the [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0) (Windows 10 1809 or later, Windows 11).

Download `hotkey-finder-win-x64` from the latest successful **build** run under Actions, unzip, and run `HotkeyFinder.exe`.

Or build it:

```
dotnet publish src/HotkeyFinder/HotkeyFinder.csproj -c Release -r win-x64 --self-contained false -o publish
publish\HotkeyFinder.exe
```

Command line, no window:

```
HotkeyFinder.exe --report hotkeys.txt
```

It changes nothing on the PC and writes nothing except the report you ask for.

## Project layout

```
src/HotkeyFinder.Core/   no Windows calls: key names and parsing, the combination list,
                         .lnk header reading, the known-defaults list, matching, search, report
src/HotkeyFinder/        the Windows app: RegisterHotKey test, shortcut search, window
tests/                   xUnit tests for everything in Core (run on Linux or Windows)
```

```
dotnet test tests/HotkeyFinder.Tests
```

## License

MIT. See [LICENSE](LICENSE).

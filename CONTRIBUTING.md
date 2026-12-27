# Contributing to hotkey-finder

The goal: **say who holds a hotkey whenever it can be known, and say "unknown" when it cannot.** Never guess an owner.

## Adding a known default

Most useful contributions are one entry in `src/HotkeyFinder.Core/known-hotkeys.json`:

```json
{ "keys": "Ctrl+Shift+Space", "owner": "Example App", "action": "open quick search", "source": "https://example.com/docs/shortcuts", "process": "ExampleApp" }
```

- `source` must be an `https` link to where the **app itself** documents the default. Blog posts and forum answers are not enough.
- `process` is the process name from Task Manager > Details, without `.exe`. Leave it out only for Windows' own shortcuts.
- `"{0-9}"` in `keys` expands to ten entries (Win+{0-9}).
- The tests load the whole file, so a typo in a key name fails `dotnet test`.

## Code

- Logic goes in `HotkeyFinder.Core` (no Windows calls) with a test in `tests/`.
- The app project holds only what has to touch Windows: RegisterHotKey, the shortcut search, the window.
- No code that injects into, hooks or reads the memory of other processes. That is out of scope on purpose.

## Before a pull request

```
dotnet test tests/HotkeyFinder.Tests
dotnet build HotkeyFinder.sln
```

Say in the PR whether you tried it on real Windows and which build.

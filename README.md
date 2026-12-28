# Notepad 11

A lightweight **native Windows text and code editor** with tabs, themes and optional syntax highlighting — built on the Scintilla/Lexilla editor engine. Saving writes directly to the file you choose, on any drive or folder.

**Made by mk** ([mohith-krishnaa](https://github.com/mohith-krishnaa) on GitHub).

## Screenshots

Python with syntax highlighting, line numbers, folding and indent guides:

![Notepad 11 editing a Python file](screenshots/01-python-highlighting.png)

Inline Find with a live match count:

![Notepad 11 find panel](screenshots/02-find-replace.png)

Multiple tabs — Python and JSON side by side:

![Notepad 11 with several tabs open](screenshots/03-multi-tab.png)

(The original browser version — `index.html`, `styles.css`, `app.js` — is still in this folder as a fallback; `Open Notepad 11.cmd` prefers the native exe when it exists.)

## Install (recommended for sharing)

Run **`Notepad11-Setup.exe`** — a per-user installer (no admin rights needed) that installs to `%LOCALAPPDATA%\Programs\Notepad11`, adds a **Notepad 11** Start Menu shortcut (optional desktop shortcut), and registers a normal Windows uninstaller. It can also (on by default) add **“Open with Notepad 11”** to Explorer: the Open-with list for text/code files (`.txt`, `.md`, `.py`, `.json`, `.html`, …) and a right-click entry for any file — without changing your default apps. Uninstalling removes all of it; your settings and session in `%APPDATA%\Notepad11\` are kept.

Prefer no install? Download/unzip **`Notepad11-Portable.zip`** anywhere and run `Notepad11.exe` from the folder.

**System requirements:** Windows 7 SP1 (64-bit) or later, including Windows 10 and Windows 11, with the .NET Framework 4.x runtime (built into Windows 8 and later; Windows 7 users may need to install it). Developed and tested on Windows 10 22H2 (64-bit). Total installed size is under 7 MB.

> **SmartScreen note:** `Notepad11-Setup.exe` is unsigned (this is an independent hobby release), so Windows may show a blue SmartScreen warning. Click **More info → Run anyway** to install — this prompt is normal for unsigned indie apps and disappears as downloads grow.

## Open it

Double-click **`Open Notepad 11.cmd`**, or run **`Notepad11.exe`** directly. You can also pass files on the command line, e.g. `Notepad11.exe notes.txt code.py`.

Keep `Scintilla.dll` and `Lexilla.dll` next to `Notepad11.exe` — the app needs them to run.

## Features

- **Tabs** — new/close/reorder via the tab strip, middle-click or right-click (Close, Close other tabs, Copy full path, Open containing folder). `Ctrl+Tab` / `Ctrl+Shift+Tab` switch tabs.
- **Real file saving** — native Open / Save As dialogs, atomic writes (temp file + replace), with encoding choices (UTF-8, UTF-8 BOM, UTF-16 LE/BE, ANSI) and a warning if saving ANSI would lose characters. Line endings CRLF / LF / CR are detected, preserved, and switchable from the status bar.
- **Syntax highlighting** for 21 languages (Python, C/C++, C#, Java, JS/TS, Go, Rust, CSS, HTML, XML, JSON, Markdown, SQL, Shell, PowerShell, Batch, YAML, INI, Plain Text), auto-detected from the extension or shebang, and changeable any time via the **Language** menu or the status bar.
- **Coding helpers** — line numbers, code folding, indent guides, auto-indent, auto-close brackets/quotes (with type-over), duplicate/delete/move lines, toggle comment (`Ctrl+/`), uppercase/lowercase selection, go-to-line (`Ctrl+G`).
- **Find & Replace** — inline panel with match counter, match-case / whole-word / regex toggles, Replace and Replace all, `F3` / `Shift+F3` navigation.
- **Themes** — Light, Dark, or follow the Windows system setting (the title bar follows too). Editor font, size, tab size and window position are remembered.
- **Session restore** — open tabs (including unsaved changes), caret positions and settings come back after a restart. Stored in `%APPDATA%\Notepad11\`.
- **Single instance + taskbar Jump List** — launching Notepad 11 again (e.g. via "Open with" or the command line) opens files in the existing window instead of spawning a new one; **File → New window** still opens a separate window. Right-click the taskbar icon to jump straight back to recent files (populated when the app is installed).
- **Zoom** — `Ctrl+Plus` / `Ctrl+Minus` / `Ctrl+0`, `Ctrl+Mouse wheel`, or the status-bar percentage. Zoom is remembered **per tab**.
- **Status bar** — line/column, character, word and selection counts; clickable language, zoom, line-ending and encoding indicators, plus an AutoSave on/off toggle.
- **Auto-save** (optional) — named files save automatically a few seconds after you stop typing (File menu / status bar / Settings). Untitled tabs are still protected by session restore.
- **Split view** — `Ctrl+\` shows a second editor pane beside the first (remembered across restarts; File → Open in split pane picks what it shows).
- **Markdown preview** — View → Markdown preview renders `.md` files live beside the editor.
- **Search in Files** — `Ctrl+Shift+F` searches a folder tree and lists matches; double-click a result to jump to that line.
- **Print** — `Ctrl+P` prints the current document with its syntax colours.
- **Drag & drop** — drop files from Explorer onto the window to open them.
- **Bracket matching** — the matching bracket highlights as you move the caret (View menu).
- **Update checks** — Help → Check for updates (and optionally once a day on startup) compares against GitHub Releases.
- **Portable mode** — drop an empty file named `portable` beside the exe and settings/session are stored in a `.notepad11-data` folder there instead of `%APPDATA%`.
- Unsaved-changes prompts (Save / Don't save / Cancel), recent-files menu, toasts, and a first-run welcome tab.

Lightweight by design: plain WinForms on the .NET Framework with two native DLLs — it launches instantly and runs comfortably on low-end hardware. Settings and session live in `%APPDATA%\Notepad11\` (`settings.ini`, `session.dat`).

## Keyboard shortcuts

| Shortcut | Action |
| --- | --- |
| `Ctrl+N` / `Ctrl+Shift+N` | New tab / new window |
| `Ctrl+O` | Open file |
| `Ctrl+S` / `Ctrl+Shift+S` | Save / Save as |
| `Ctrl+W` / `Ctrl+F4` | Close tab |
| `Ctrl+Tab` / `Ctrl+Shift+Tab` | Next / previous tab |
| `Ctrl+P` | Print |
| `Ctrl+F` / `Ctrl+H` | Find / Find and replace |
| `Ctrl+Shift+F` | Search in Files |
| `Ctrl+\` | Toggle split view |
| `F3` / `Shift+F3` | Next / previous match |
| `Esc` | Close find panel / menu |
| `Ctrl+G` | Go to line |
| `F5` | Insert date and time |
| `Ctrl+D` / `Ctrl+Shift+D` | Duplicate line / delete line |
| `Alt+Up` / `Alt+Down` | Move line(s) |
| `Ctrl+/` | Toggle comment |
| `Ctrl+Shift+U` / `Ctrl+U` | Uppercase / lowercase selection |
| `Ctrl+Z` / `Ctrl+Y` | Undo / redo |
| `Ctrl++` / `Ctrl+-` / `Ctrl+0` | Zoom in / out / reset (`Ctrl+Mouse wheel` too) |
| `Ctrl+,` | Settings |
| `Alt+F/E/V/O/L/H` | Open File / Edit / View / Format / Language / Help menus |

## Folder contents

| File | Purpose |
| --- | --- |
| `Notepad11.exe` | The native app |
| `Scintilla.dll`, `Lexilla.dll` | Editor engine (Scintilla 5.7 / Lexilla 5.7) — keep next to the exe |
| `Open Notepad 11.cmd` | Launches the native app (falls back to the web version) |
| `Native\` | C# sources (`*.cs`), `build.ps1`, `app.ico`, `app.manifest`, `dlls\` |
| `index.html`, `styles.css`, `app.js` | The original browser version |

## Rebuilding

Requires only Windows with the .NET Framework 4.x built-in compiler (no SDK install):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Native\build.ps1
```

This compiles `Native\*.cs` to `Notepad11.exe` (with icon and manifest) and copies the Scintilla/Lexilla DLLs next to it. The DLLs in `Native\dlls\` are the official Scintilla/Lexilla 5.7 builds.

To rebuild the installer (requires [Inno Setup](https://jrsoftware.org/isdl.php)):

```powershell
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" Installer\Notepad11.iss
```

This produces `Notepad11-Setup.exe` in the project root. For a portable download, zip together `Notepad11.exe`, `Scintilla.dll` and `Lexilla.dll`.

## Notes

- Editor engine: [Scintilla](https://www.scintilla.org) and Lexilla 5.7, BSD-style licence (see Help → About in the app).
- No telemetry and no internet connection required.
- Files over 64 MB are refused with an explanation rather than opened partially.

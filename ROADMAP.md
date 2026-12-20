# Notepad 11 — Roadmap

Created by mk ([mohith-krishnaa](https://github.com/mohith-krishnaa)).

## Done

- **v1.0.0** (Dec 2026) — native Windows editor: tabs, themes (light/dark/system), find & replace, syntax highlighting for 21 languages, session restore, encodings/line endings, Inno Setup installer, GitHub release.
- **Explorer integration** — "Open with Notepad 11" (right-click verb + Open-with list for 27 text/code extensions), registered by the installer, removed cleanly on uninstall.
- **README polish** — screenshots, repo topics, SmartScreen note.
- **v1.1.0** (Dec 2026) — single-instance forwarding (second launch opens in the existing window; File → New window still separate) and a taskbar Jump List of recent files (populated for installed builds).
- **CI** — GitHub Actions builds the exe + installer on every push and uploads artifacts.

## Planned — last week of December 2026 (planning session)

Pick based on time and interest; suggested order:

1. **Quick-wins pack**
   - Print (`Ctrl+P`) via Scintilla printing
   - Bracket-match highlighting toggle
   - Drag-and-drop files onto the window/tab strip
   - Per-tab zoom memory
   - Portable mode: if `settings.ini` sits next to the exe, use a local data folder instead of `%APPDATA%`
2. **Split view** — two editors side by side (`Ctrl+\` to toggle), independent documents/scroll.
3. **Search in Files** — search/replace across a folder with a results list; click to jump to the line.
4. **Markdown preview pane** — side-by-side rendered preview for `.md` files.
5. **Check for updates** — Help menu item that checks GitHub releases and notifies when a newer version exists.

## Bigger / later candidates

- Minimap
- Git diff gutter markers
- Custom theme editor / theme import-export
- Named workspaces (saved tab sets)
- MSIX packaging / code signing (needs a paid certificate; improves SmartScreen behaviour)

## Release checklist (for each version)

1. Bump version in `Native\AssemblyInfo.cs` and `Installer\Notepad11.iss`
2. `Native\build.ps1`, then compile the installer with ISCC
3. Smoke-test: launch, open/edit/save, find, close; installer install → launch → uninstall
4. Update README/release notes, commit, push (CI should go green)
5. Create the GitHub release with `Notepad11-Setup.exe` + `Notepad11-Portable.zip`

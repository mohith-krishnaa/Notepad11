# Notepad 11 — Roadmap

Created by mk ([mohith-krishnaa](https://github.com/mohith-krishnaa)).

## Done

- **v1.0.0** (Dec 2026) — native Windows editor: tabs, themes (light/dark/system), find & replace, syntax highlighting for 21 languages, session restore, encodings/line endings, Inno Setup installer, GitHub release.
- **Explorer integration** — "Open with Notepad 11" (right-click verb + Open-with list for 27 text/code extensions), registered by the installer, removed cleanly on uninstall.
- **README polish** — screenshots, repo topics, SmartScreen note.
- **v1.1.0** (Dec 2026) — single-instance forwarding (second launch opens in the existing window; File → New window still separate) and a taskbar Jump List of recent files (populated for installed builds).
- **CI** — GitHub Actions builds the exe + installer on every push and uploads artifacts.

## Done in v1.2.0 (Dec 2026)

All nine planned features plus autosave and a UI/UX pass:

1. **Quick-wins pack** — Print (`Ctrl+P`), bracket-match highlighting, drag-and-drop files, per-tab zoom memory, portable mode (empty `portable` marker file beside the exe → `.notepad11-data` folder).
2. **Split view** — two editors side by side (`Ctrl+\`), remembered splitter position and secondary file.
3. **Search in Files** — `Ctrl+Shift+F` folder search with a results list; double-click jumps to the line.
4. **Markdown preview pane** — live rendered preview for `.md` files (dependency-free renderer).
5. **Check for updates** — Help menu + optional once-a-day startup check against GitHub Releases.
6. **Auto-save** — named files write silently after edits (configurable delay); status-bar toggle.
7. **UI/UX pass** — pane-aware shortcut routing, remembered splitter positions, autosave status segment, crash logging.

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

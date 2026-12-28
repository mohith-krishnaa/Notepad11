using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Notepad11
{
    public sealed partial class MainForm
    {
        // =====================================================================================
        //  Menus
        // =====================================================================================

        private List<MenuEntry> BuildMenu(int index)
        {
            List<MenuEntry> m = new List<MenuEntry>();
            Document d = active;
            ScintillaControl ed = (d != null && d.Editor != null && !d.Editor.IsDisposed) ? d.Editor : null;
            switch (index)
            {
                case 0: // File
                    m.Add(MenuEntry.Item("New tab", "Ctrl+N", delegate { NewTab(); }));
                    m.Add(MenuEntry.Item("New window", "Ctrl+Shift+N", delegate { Program.StartNewWindow(); }));
                    m.Add(MenuEntry.Item("Open...", "Ctrl+O", delegate { OpenFileDialog(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(new MenuEntry { Text = "Save", Shortcut = "Ctrl+S", OnClick = delegate { SaveActive(); }, Enabled = delegate { return active != null; } });
                    m.Add(new MenuEntry { Text = "Save as...", Shortcut = "Ctrl+Shift+S", OnClick = delegate { if (active != null) SaveDocumentAs(active); }, Enabled = delegate { return active != null; } });
                    m.Add(new MenuEntry { Text = "Print...", Shortcut = "Ctrl+P", OnClick = delegate { PrintActive(); }, Enabled = delegate { return active != null; } });
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Search in Files...", "Ctrl+Shift+F", delegate { ShowSearchInFiles(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Check("Auto-save named files", "", delegate { return settings.AutoSave; }, delegate { settings.AutoSave = !settings.AutoSave; settings.Save(); if (settings.AutoSave) ScheduleAutoSave(); }));
                    m.Add(MenuEntry.Check("Split view", "Ctrl+\\", delegate { return settings.SplitView; }, delegate { ApplySplitView(!settings.SplitView, false); }));
                    m.Add(MenuEntry.Item("Open in split pane...", "", delegate { ApplySplitView(true, false); OpenSecondaryDialog(); }));
                    if (settings.RecentFiles.Count > 0)
                    {
                        m.Add(MenuEntry.Sep());
                        m.Add(MenuEntry.Label("Recent files"));
                        int n = 0;
                        foreach (string rf in settings.RecentFiles.ToArray())
                        {
                            if (n >= 8) break;
                            n++;
                            string path = rf;
                            string name = "";
                            string dir = "";
                            try { name = Path.GetFileName(path); dir = Path.GetDirectoryName(path); } catch { name = path; }
                            string label = n + "   " + name + "    " + ShortenPath(dir, 38);
                            m.Add(MenuEntry.Item(label, "", delegate { OpenFile(path); }));
                        }
                        m.Add(MenuEntry.Item("Clear recent files", "", delegate { settings.RecentFiles.Clear(); settings.Save(); }));
                    }
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Close tab", "Ctrl+W", delegate { CloseActiveTab(); }));
                    m.Add(MenuEntry.Item("Settings...", "Ctrl+,", delegate { OpenSettings(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Exit", "Alt+F4", delegate { Close(); }));
                    break;

                case 1: // Edit
                    m.Add(new MenuEntry { Text = "Undo", Shortcut = "Ctrl+Z", OnClick = delegate { if (active != null) { CommandDoc().Editor.Undo(); FocusEditor(); } }, Enabled = delegate { return ed != null && ed.CanUndo(); } });
                    m.Add(new MenuEntry { Text = "Redo", Shortcut = "Ctrl+Y", OnClick = delegate { if (active != null) { CommandDoc().Editor.Redo(); FocusEditor(); } }, Enabled = delegate { return ed != null && ed.CanRedo(); } });
                    m.Add(MenuEntry.Sep());
                    m.Add(new MenuEntry { Text = "Cut", Shortcut = "Ctrl+X", OnClick = delegate { if (active != null) { CommandDoc().Editor.Cut(); FocusEditor(); } }, Enabled = delegate { return ed != null && ed.HasSelection; } });
                    m.Add(new MenuEntry { Text = "Copy", Shortcut = "Ctrl+C", OnClick = delegate { if (active != null) { CommandDoc().Editor.Copy(); FocusEditor(); } }, Enabled = delegate { return ed != null && ed.HasSelection; } });
                    m.Add(new MenuEntry { Text = "Paste", Shortcut = "Ctrl+V", OnClick = delegate { if (active != null) { CommandDoc().Editor.Paste(); FocusEditor(); } }, Enabled = delegate { return ed != null && Clipboard.ContainsText(); } });
                    m.Add(new MenuEntry { Text = "Select all", Shortcut = "Ctrl+A", OnClick = delegate { if (active != null) { CommandDoc().Editor.SelectAll(); FocusEditor(); } }, Enabled = delegate { return ed != null; } });
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Find...", "Ctrl+F", delegate { ShowFind(false); }));
                    m.Add(MenuEntry.Item("Replace...", "Ctrl+H", delegate { ShowFind(true); }));
                    m.Add(MenuEntry.Item("Find next", "F3", delegate { if (findPanel.Visible) FindNextFromPanel(false); else ShowFind(false); }));
                    m.Add(MenuEntry.Item("Find previous", "Shift+F3", delegate { FindNextFromPanel(true); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Go to line...", "Ctrl+G", delegate { GoToLineDialog(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Duplicate line", "Ctrl+D", delegate { DuplicateLine(); }));
                    m.Add(MenuEntry.Item("Delete line", "Ctrl+Shift+D", delegate { DeleteLineCmd(); }));
                    m.Add(MenuEntry.Item("Move line up", "Alt+Up", delegate { MoveLines(-1); }));
                    m.Add(MenuEntry.Item("Move line down", "Alt+Down", delegate { MoveLines(1); }));
                    m.Add(MenuEntry.Item("Toggle comment", "Ctrl+/", delegate { ToggleComment(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Uppercase selection", "Ctrl+Shift+U", delegate { TransformCase(true); }));
                    m.Add(MenuEntry.Item("Lowercase selection", "Ctrl+U", delegate { TransformCase(false); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Time/date", "F5", delegate { InsertDateTime(); }));
                    break;

                case 2: // View
                    m.Add(MenuEntry.Item("Zoom in", "Ctrl++", delegate { ZoomBy(1); }));
                    m.Add(MenuEntry.Item("Zoom out", "Ctrl+-", delegate { ZoomBy(-1); }));
                    m.Add(MenuEntry.Item("Reset zoom", "Ctrl+0", delegate { ZoomReset(); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Check("Word wrap", "", delegate { return settings.WordWrap; }, delegate { settings.WordWrap = !settings.WordWrap; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Show whitespace", "", delegate { return settings.ShowWhitespace; }, delegate { settings.ShowWhitespace = !settings.ShowWhitespace; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Indent guides", "", delegate { return settings.IndentGuides; }, delegate { settings.IndentGuides = !settings.IndentGuides; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Highlight current line", "", delegate { return settings.HighlightCurrentLine; }, delegate { settings.HighlightCurrentLine = !settings.HighlightCurrentLine; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Line numbers", "", delegate { return settings.LineNumbers; }, delegate { settings.LineNumbers = !settings.LineNumbers; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Status bar", "", delegate { return settings.ShowStatusBar; }, delegate { settings.ShowStatusBar = !settings.ShowStatusBar; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Highlight matching bracket", "", delegate { return settings.BracketHighlight; }, delegate { settings.BracketHighlight = !settings.BracketHighlight; settings.Save(); if (!settings.BracketHighlight && active != null) active.Editor.BraceHighlight(-1, -1); else if (active != null) UpdateBraceHighlight(active); }));
                    m.Add(MenuEntry.Check("Markdown preview", "", delegate { return settings.PreviewPane; }, delegate { ApplyPreview(!settings.PreviewPane, true); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Label("Theme"));
                    m.Add(MenuEntry.Radio("Use system setting", delegate { return settings.Theme == "system"; }, delegate { SetThemeChoice("system"); }));
                    m.Add(MenuEntry.Radio("Light", delegate { return settings.Theme == "light"; }, delegate { SetThemeChoice("light"); }));
                    m.Add(MenuEntry.Radio("Dark", delegate { return settings.Theme == "dark"; }, delegate { SetThemeChoice("dark"); }));
                    break;

                case 3: // Format
                    m.Add(MenuEntry.Label("Line endings"));
                    m.Add(MenuEntry.Radio("Windows (CRLF)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_CRLF; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_CRLF); }));
                    m.Add(MenuEntry.Radio("Unix / Linux (LF)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_LF; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_LF); }));
                    m.Add(MenuEntry.Radio("Classic Mac (CR)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_CR; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_CR); }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Label("Encoding (used when saving)"));
                    foreach (TextEncodingKind k in new TextEncodingKind[] { TextEncodingKind.Utf8, TextEncodingKind.Utf8Bom, TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, TextEncodingKind.Ansi })
                    {
                        TextEncodingKind captured = k;
                        string label = k == TextEncodingKind.Utf8 ? "UTF-8" : k == TextEncodingKind.Utf8Bom ? "UTF-8 with BOM" : k == TextEncodingKind.Utf16LE ? "UTF-16 LE" : k == TextEncodingKind.Utf16BE ? "UTF-16 BE" : "ANSI (Windows-1252)";
                        m.Add(MenuEntry.Radio(label, delegate { return active != null && active.Encoding == captured; }, delegate { if (active != null) SetEncoding(active, captured); }));
                    }
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Check("Insert spaces instead of tabs", "", delegate { return settings.UseSpaces; }, delegate { settings.UseSpaces = !settings.UseSpaces; ReapplyAllSettings(); }));
                    m.Add(MenuEntry.Check("Auto-indent", "", delegate { return settings.AutoIndent; }, delegate { settings.AutoIndent = !settings.AutoIndent; settings.Save(); }));
                    m.Add(MenuEntry.Check("Auto-close brackets and quotes", "", delegate { return settings.AutoCloseBrackets; }, delegate { settings.AutoCloseBrackets = !settings.AutoCloseBrackets; settings.Save(); }));
                    break;

                case 4: // Language
                    m.Add(MenuEntry.Label("Syntax highlighting"));
                    foreach (LanguageDef lang in Languages.All)
                    {
                        LanguageDef captured = lang;
                        m.Add(MenuEntry.Radio(lang.Name, delegate { return active != null && active.Language == captured; }, delegate { if (active != null) SetLanguage(active, captured); }));
                    }
                    break;

                case 5: // Help
                    m.Add(MenuEntry.Item("Check for updates", "", delegate { CheckForUpdatesManual(); }));
                    m.Add(MenuEntry.Item("Keyboard shortcuts", "", delegate { ShowShortcuts(); }));
                    m.Add(MenuEntry.Item("About Notepad 11", "", delegate { ShowAbout(); }));
                    m.Add(MenuEntry.Item("mk on GitHub", "", delegate
                    {
                        try { Process.Start("https://github.com/mohith-krishnaa"); } catch { }
                    }));
                    m.Add(MenuEntry.Sep());
                    m.Add(MenuEntry.Item("Open settings folder", "", delegate
                    {
                        try { Directory.CreateDirectory(AppSettings.AppDataDir); Process.Start("explorer.exe", "\"" + AppSettings.AppDataDir + "\""); } catch { }
                    }));
                    break;
            }
            return m;
        }

        private static string ShortenPath(string path, int max)
        {
            if (string.IsNullOrEmpty(path)) return "";
            if (path.Length <= max) return path;
            int keep = Math.Max(4, max - 1);
            return "â€¦" + path.Substring(path.Length - keep);
        }

        private void ShowTabContextMenu(int index, Point screenPoint)
        {
            if (index < 0 || index >= docs.Count) return;
            Document doc = docs[index];
            List<MenuEntry> items = new List<MenuEntry>();
            items.Add(MenuEntry.Item("Close", "", delegate { CloseTab(doc); }));
            items.Add(MenuEntry.Item("Close other tabs", "", delegate { CloseOtherTabs(doc); }));
            items.Add(MenuEntry.Item("Save", "", delegate { if (doc.Editor.GetModify() || string.IsNullOrEmpty(doc.FilePath)) SaveDocument(doc); }));
            if (!string.IsNullOrEmpty(doc.FilePath))
            {
                items.Add(MenuEntry.Sep());
                items.Add(MenuEntry.Item("Copy full path", "", delegate
                {
                    try { Clipboard.SetText(doc.FilePath); ShowToast("Path copied to clipboard"); } catch { }
                }));
                items.Add(MenuEntry.Item("Open containing folder", "", delegate
                {
                    try { Process.Start("explorer.exe", "/select,\"" + doc.FilePath + "\""); } catch { }
                }));
            }
            Point client = PointToClient(screenPoint);
            client.Y = Math.Min(client.Y, Height - Ui.S(160));
            MenuPopup.ShowAt(this, palette, items, client, AfterMenuClosed);
        }

        private void CloseOtherTabs(Document keep)
        {
            foreach (Document d in docs.ToArray())
            {
                if (d == keep) continue;
                if (!docs.Contains(d)) continue;
                if (!CloseTab(d)) break;
            }
            if (docs.Contains(keep)) Activate(keep);
            FocusEditor();
        }

        private void SetThemeChoice(string theme)
        {
            settings.Theme = theme;
            ReapplyAllSettings();
        }

        private void ReapplyAllSettings()
        {
            settings.Normalize();
            settings.Save();
            status.Visible = settings.ShowStatusBar;
            ApplyPalette(settings.ResolveTheme());
        }

        private void ReapplyEditorAppearance()
        {
            foreach (Document d in docs)
            {
                if (d.Editor == null || d.Editor.IsDisposed) continue;
                d.Editor.ApplyAppearance(palette, settings, d.Language, d.Zoom);
                d.Editor.SetEolMode(d.EolMode);
            }
            if (secondaryDoc != null && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
            {
                secondaryDoc.Editor.ApplyAppearance(palette, settings, secondaryDoc.Language, secondaryDoc.Zoom);
                secondaryDoc.Editor.SetEolMode(secondaryDoc.EolMode);
            }
            if (active != null && !active.Editor.IsDisposed)
            {
                active.Editor.RefreshLineNumberWidthIfNeeded(settings.LineNumbers);
                if (findPanel.Visible) findPanel.ApplyPalette();
            }
            if (previewSplit != null) previewBrowser.BackColor = palette.EditorBg;
            UpdateStatusLight();
        }

        // =====================================================================================
        //  Settings dialog
        // =====================================================================================

        private void OpenSettings()
        {
            using (SettingsForm f = new SettingsForm(palette, settings))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    settings.Save();
                    status.Visible = settings.ShowStatusBar;
                    ApplyPalette(settings.ResolveTheme());
                    ShowToast("Settings saved");
                }
            }
            FocusEditor();
        }

        // =====================================================================================
        //  Format / language / zoom
        // =====================================================================================

        private void SetEol(Document doc, int mode)
        {
            if (doc == null || doc.EolMode == mode) return;
            doc.EolMode = mode;
            doc.Editor.SetEolMode(mode);
            doc.Editor.ConvertEols(mode);
            sessionDirty = true;
            UpdateStatusLight();
            ShowToast("Line endings: " + FileCodec.EolName(mode));
            FocusEditor();
        }

        private void SetEncoding(Document doc, TextEncodingKind kind)
        {
            if (doc == null) return;
            doc.Encoding = kind;
            sessionDirty = true;
            UpdateStatusLight();
            ShowToast("Encoding: " + FileCodec.EncodingName(kind) + " (applies when saving)");
            FocusEditor();
        }

        private void SetLanguage(Document doc, LanguageDef lang)
        {
            if (doc == null || lang == null) return;
            doc.Language = lang;
            doc.LanguageManual = true;
            doc.Editor.SetLexer(lang);
            doc.Editor.ApplyAppearance(palette, settings, lang, doc.Zoom);
            sessionDirty = true;
            UpdateStatusLight();
            RefreshPreviewVisibility();
            ShowToast("Language: " + lang.Name);
            FocusEditor();
        }

        /// <summary>Per-tab zoom (v1.2): adjusts the focused document only; new tabs inherit settings.Zoom.</summary>
        public void ZoomBy(int delta)
        {
            Document d = FocusedDoc() ?? active;
            if (d == null || d.Editor == null || d.Editor.IsDisposed) return;
            int z = Math.Max(-10, Math.Min(30, d.Zoom + delta));
            if (z == d.Zoom) return;
            d.Zoom = z;
            d.Editor.SetZoom(z);
            sessionDirty = true;
            UpdateStatusLight();
        }

        private void ZoomReset()
        {
            Document d = FocusedDoc() ?? active;
            if (d == null || d.Editor == null || d.Editor.IsDisposed) return;
            if (d.Zoom == 0) return;
            d.Zoom = 0;
            d.Editor.SetZoom(0);
            sessionDirty = true;
            UpdateStatusLight();
        }

        // status bar popups
        private void ShowStatusPopup(List<MenuEntry> entries)
        {
            Point client = PointToClient(Cursor.Position);
            int h = entries.Count * Ui.S(27) + Ui.S(24);
            int x = Math.Max(Ui.S(8), Math.Min(Width - Ui.S(220), client.X - Ui.S(80)));
            int y = Math.Max(Ui.S(40), client.Y - h);
            MenuPopup.ShowAt(this, palette, entries, new Point(x, y), AfterMenuClosed);
        }

        private void ShowLanguagePopup()
        {
            List<MenuEntry> items = new List<MenuEntry>();
            foreach (LanguageDef lang in Languages.All)
            {
                LanguageDef captured = lang;
                items.Add(MenuEntry.Radio(lang.Name, delegate { return active != null && active.Language == captured; }, delegate { if (active != null) SetLanguage(active, captured); }));
            }
            ShowStatusPopup(items);
        }

        private void ShowZoomPopup()
        {
            List<MenuEntry> items = new List<MenuEntry>();
            items.Add(MenuEntry.Item("Zoom in", "Ctrl++", delegate { ZoomBy(1); }));
            items.Add(MenuEntry.Item("Zoom out", "Ctrl+-", delegate { ZoomBy(-1); }));
            items.Add(MenuEntry.Item("Reset zoom (100%)", "Ctrl+0", delegate { ZoomReset(); }));
            ShowStatusPopup(items);
        }

        private void ShowEolPopup()
        {
            List<MenuEntry> items = new List<MenuEntry>();
            items.Add(MenuEntry.Radio("Windows (CRLF)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_CRLF; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_CRLF); }));
            items.Add(MenuEntry.Radio("Unix / Linux (LF)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_LF; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_LF); }));
            items.Add(MenuEntry.Radio("Classic Mac (CR)", delegate { return active != null && active.EolMode == ScintillaControl.SC_EOL_CR; }, delegate { if (active != null) SetEol(active, ScintillaControl.SC_EOL_CR); }));
            ShowStatusPopup(items);
        }

        private void ShowEncodingPopup()
        {
            List<MenuEntry> items = new List<MenuEntry>();
            foreach (TextEncodingKind k in new TextEncodingKind[] { TextEncodingKind.Utf8, TextEncodingKind.Utf8Bom, TextEncodingKind.Utf16LE, TextEncodingKind.Utf16BE, TextEncodingKind.Ansi })
            {
                TextEncodingKind captured = k;
                string label = k == TextEncodingKind.Utf8 ? "UTF-8" : k == TextEncodingKind.Utf8Bom ? "UTF-8 with BOM" : k == TextEncodingKind.Utf16LE ? "UTF-16 LE" : k == TextEncodingKind.Utf16BE ? "UTF-16 BE" : "ANSI (Windows-1252)";
                items.Add(MenuEntry.Radio(label, delegate { return active != null && active.Encoding == captured; }, delegate { if (active != null) SetEncoding(active, captured); }));
            }
            ShowStatusPopup(items);
        }

        // =====================================================================================
        //  Editing commands
        // =====================================================================================

        private bool HaveActiveEditor()
        {
            Document d = CommandDoc();
            return d != null && d.Editor != null && !d.Editor.IsDisposed;
        }

        private void DuplicateLine()
        {
            if (!HaveActiveEditor()) return;
            CommandDoc().Editor.Send(ScintillaControl.SCI_LINEDUPLICATE);
            FocusEditor();
        }

        private void DeleteLineCmd()
        {
            if (!HaveActiveEditor()) return;
            CommandDoc().Editor.Send(ScintillaControl.SCI_LINEDELETE);
            FocusEditor();
        }

        private void MoveLines(int dir)
        {
            if (!HaveActiveEditor()) return;
            CommandDoc().Editor.Send(dir < 0 ? ScintillaControl.SCI_MOVESELECTEDLINESUP : ScintillaControl.SCI_MOVESELECTEDLINESDOWN);
            FocusEditor();
        }

        private void TransformCase(bool upper)
        {
            if (!HaveActiveEditor()) return;
            if (!CommandDoc().Editor.HasSelection) { ShowToast("Select some text first"); FocusEditor(); return; }
            CommandDoc().Editor.Send(upper ? ScintillaControl.SCI_UPPERCASE : ScintillaControl.SCI_LOWERCASE);
            FocusEditor();
        }

        private void InsertDateTime()
        {
            if (!HaveActiveEditor()) return;
            string stamp = DateTime.Now.ToString("h:mm tt M/d/yyyy");
            CommandDoc().Editor.ReplaceSel(stamp);
            FocusEditor();
        }

        private void GoToLineDialog()
        {
            if (!HaveActiveEditor()) return;
            ScintillaControl ed = CommandDoc().Editor;
            int lines = ed.LineCount;
            int current = ed.LineFromPosition(ed.CurrentPos) + 1;
            string res = PromptDialog.ShowNumber(this, palette, "Go to line", "Line number (1 - " + lines + "):", current.ToString());
            if (!string.IsNullOrEmpty(res))
            {
                int n;
                if (int.TryParse(res.Trim(), out n))
                {
                    n = Math.Max(1, Math.Min(lines, n));
                    ed.GotoLine(n - 1);
                }
            }
            FocusEditor();
        }

        private static bool IsWordByte(int b)
        {
            if (b >= 0x80) return true;
            char c = (char)b;
            return char.IsLetterOrDigit(c) || c == '_';
        }

        private void ToggleComment()
        {
            if (!HaveActiveEditor()) return;
            Document doc = active;
            ScintillaControl ed = doc.Editor;
            string langId = doc.Language != null ? doc.Language.Id : "text";
            string lineToken = null;
            switch (langId)
            {
                case "python": case "bash": case "yaml": case "ini": case "powershell": lineToken = "#"; break;
                case "sql": lineToken = "--"; break;
                case "batch": lineToken = "REM"; break;
                case "cpp": case "csharp": case "java": case "javascript": case "go": case "rust": lineToken = "//"; break;
                case "css": ToggleBlockComment("/*", "*/"); return;
                case "html": case "xml": case "markdown": ToggleBlockComment("<!--", "-->"); return;
                default:
                    ShowToast("Comment toggling is not available for " + (doc.Language != null ? doc.Language.Name : "this language"));
                    FocusEditor();
                    return;
            }

            int selStart = ed.SelectionStart, selEnd = ed.SelectionEnd;
            if (selEnd < selStart) { int t = selStart; selStart = selEnd; selEnd = t; }
            int firstLine = ed.LineFromPosition(selStart);
            int lastLine = ed.LineFromPosition(selEnd);
            if (lastLine > firstLine && selEnd == ed.PositionFromLine(lastLine)) lastLine--;

            bool anyCode = false, allCommented = true;
            int minIndent = int.MaxValue;
            int tlen = lineToken.Length;
            for (int line = firstLine; line <= lastLine; line++)
            {
                int ls = ed.PositionFromLine(line);
                int le = ed.GetLineEndPosition(line);
                int p = ls;
                while (p < le && (ed.GetCharAt(p) == ' ' || ed.GetCharAt(p) == '\t')) p++;
                if (p >= le) continue;
                anyCode = true;
                if (p - ls < minIndent) minIndent = p - ls;
                bool has = p + tlen <= le;
                for (int i = 0; has && i < tlen; i++) if (ed.GetCharAt(p + i) != lineToken[i]) has = false;
                if (has && langId == "batch" && p + tlen < le && ed.GetCharAt(p + tlen) != ' ' && ed.GetCharAt(p + tlen) != '\t') has = false;
                if (!has) allCommented = false;
            }
            if (!anyCode) { FocusEditor(); return; }

            ed.BeginUndoAction();
            if (allCommented)
            {
                for (int line = lastLine; line >= firstLine; line--)
                {
                    int ls = ed.PositionFromLine(line);
                    int le = ed.GetLineEndPosition(line);
                    int p = ls;
                    while (p < le && (ed.GetCharAt(p) == ' ' || ed.GetCharAt(p) == '\t')) p++;
                    if (p + tlen > le) continue;
                    int remove = tlen;
                    if (p + tlen < le && ed.GetCharAt(p + tlen) == ' ') remove++;
                    ed.SetTarget(p, p + remove);
                    ed.ReplaceTarget(-1, "", false);
                }
            }
            else
            {
                for (int line = lastLine; line >= firstLine; line--)
                {
                    int ls = ed.PositionFromLine(line);
                    int le = ed.GetLineEndPosition(line);
                    int p = ls;
                    while (p < le && (ed.GetCharAt(p) == ' ' || ed.GetCharAt(p) == '\t')) p++;
                    if (p >= le) continue;
                    int insertAt = Math.Min(ls + minIndent, le);
                    ed.SetTarget(insertAt, insertAt);
                    ed.ReplaceTarget(-1, lineToken + " ", false);
                }
            }
            ed.EndUndoAction();

            int newFirstPos = ed.PositionFromLine(Math.Min(firstLine, ed.LineCount - 1));
            int newLastPos = ed.GetLineEndPosition(Math.Min(lastLine, ed.LineCount - 1));
            ed.SetSel(newFirstPos, newLastPos);
            FocusEditor();
        }

        private void ToggleBlockComment(string open, string close)
        {
            ScintillaControl ed = CommandDoc().Editor;
            int ss = ed.SelectionStart, se = ed.SelectionEnd;
            if (ss > se) { int t = ss; ss = se; se = t; }
            if (ss == se) { ShowToast("Select the text to comment first"); FocusEditor(); return; }
            int a = ss, b = se;
            while (a < b && (ed.GetCharAt(a) == ' ' || ed.GetCharAt(a) == '\t' || ed.GetCharAt(a) == '\r' || ed.GetCharAt(a) == '\n')) a++;
            while (b > a && (ed.GetCharAt(b - 1) == ' ' || ed.GetCharAt(b - 1) == '\t' || ed.GetCharAt(b - 1) == '\r' || ed.GetCharAt(b - 1) == '\n')) b--;
            if (a >= b) { FocusEditor(); return; }

            string sel = ed.GetTextRange(a, b - a);
            if (sel.Length >= open.Length + close.Length && sel.StartsWith(open, StringComparison.Ordinal) && sel.EndsWith(close, StringComparison.Ordinal))
            {
                int innerStart = a + open.Length;
                int innerEnd = b - close.Length;
                string inner = ed.GetTextRange(innerStart, innerEnd - innerStart);
                int lead = 0, trail = 0;
                if (inner.Length > 0 && inner[0] == ' ') lead = 1;
                if (inner.Length - lead > 0 && inner[inner.Length - 1] == ' ') trail = 1;
                int removeStart = innerStart + lead;
                int removeEnd = innerEnd - trail;
                int newLen = removeEnd - removeStart;
                ed.BeginUndoAction();
                ed.SetTarget(innerEnd, b);
                ed.ReplaceTarget(-1, "", false);
                ed.SetTarget(a, removeStart);
                ed.ReplaceTarget(-1, "", false);
                ed.EndUndoAction();
                ed.SetSel(a, a + Math.Max(0, newLen));
            }
            else
            {
                int len = sel.Length;
                ed.BeginUndoAction();
                ed.SetTarget(b, b);
                ed.ReplaceTarget(-1, " " + close, false);
                ed.SetTarget(a, a);
                ed.ReplaceTarget(-1, open + " ", false);
                ed.EndUndoAction();
                ed.SetSel(a, a + open.Length + 1 + len + 1 + close.Length);
            }
            FocusEditor();
        }

        // =====================================================================================
        //  Keyboard shortcuts while an editor has focus
        // =====================================================================================

        public bool HandleEditorKeyDown(Keys key, Keys mods, bool sys)
        {
            bool ctrl = (mods & Keys.Control) != 0;
            bool shift = (mods & Keys.Shift) != 0;
            bool alt = (mods & Keys.Alt) != 0;

            if (alt && !ctrl && !shift)
            {
                if (key >= Keys.A && key <= Keys.Z)
                {
                    if (menuBar.IsPopupOpen || menuBar.IsMenuOpen) return false;
                    int idx = menuBar.MnemonicIndex((char)('A' + (key - Keys.A)));
                    if (idx >= 0) { menuBar.OpenMenu(idx); return true; }
                    return false;
                }
                if (key == Keys.Up) { MoveLines(-1); return true; }
                if (key == Keys.Down) { MoveLines(1); return true; }
                return false;
            }

            if (ctrl && !alt)
            {
                switch (key)
                {
                    case Keys.S: if (shift) { if (active != null) SaveDocumentAs(active); } else SaveActive(); return true;
                    case Keys.N: if (shift) Program.StartNewWindow(); else NewTab(); return true;
                    case Keys.O: if (shift) ShowFind(false); else OpenFileDialog(); return true;
                    case Keys.W: if (shift) CloseActiveTab(); else CloseActiveTab(); return true;
                    case Keys.P: PrintActive(); return true;
                    case Keys.F: if (shift) ShowSearchInFiles(); else ShowFind(false); return true;
                    case Keys.OemBackslash: ApplySplitView(!settings.SplitView, false); return true;
                    case Keys.H: ShowFind(true); return true;
                    case Keys.G: GoToLineDialog(); return true;
                    case Keys.D: if (shift) DeleteLineCmd(); else DuplicateLine(); return true;
                    case Keys.OemQuestion: ToggleComment(); return true;
                    case Keys.Oemplus:
                    case Keys.Add: ZoomBy(1); return true;
                    case Keys.OemMinus:
                    case Keys.Subtract: ZoomBy(-1); return true;
                    case Keys.D0:
                    case Keys.NumPad0: ZoomReset(); return true;
                    case Keys.Tab: NextTab(shift ? -1 : 1); return true;
                    case Keys.PageDown: NextTab(1); return true;
                    case Keys.PageUp: NextTab(-1); return true;
                    case Keys.F4: CloseActiveTab(); return true;
                    case Keys.Oemcomma: OpenSettings(); return true;
                    case Keys.U: if (shift) TransformCase(true); else TransformCase(false); return true;
                }
                return false;
            }

            if (!ctrl && !alt)
            {
                if (key == Keys.F3) { if (shift) FindNextFromPanel(true); else if (findPanel.Visible) FindNextFromPanel(false); else ShowFind(false); return true; }
                if (key == Keys.F5) { InsertDateTime(); return true; }
                if (key == Keys.F10) { menuBar.Focus(); return true; }
                if (key == Keys.Escape && findPanel.Visible) { CloseFindPanel(); return true; }
                if (key == Keys.Enter && !shift && !settings.AutoIndent && HaveActiveEditor())
                {
                    CommandDoc().Editor.ReplaceSel(FileCodec.EolText(CommandDoc().EolMode));
                    return true;
                }
            }
            return false;
        }

        // =====================================================================================
        //  Find / Replace
        // =====================================================================================

        private void WireFindPanel()
        {
            findPanel.NextRequested += delegate { FindNextFromPanel(false); };
            findPanel.PrevRequested += delegate { FindNextFromPanel(true); };
            findPanel.ReplaceOneRequested += delegate { ReplaceOne(); };
            findPanel.ReplaceAllRequested += delegate { ReplaceAll(); };
            findPanel.CloseRequested += delegate { CloseFindPanel(); };
            findPanel.OptionsChanged += delegate
            {
                settings.FindMatchCase = findPanel.MatchCase;
                settings.FindWholeWord = findPanel.WholeWord;
                settings.FindRegex = findPanel.RegexMode;
                if (HaveActiveEditor()) incrementalAnchor = active.Editor.SelectionStart;
                RefreshSearchFromQuery(true);
            };
            findPanel.QueryChanged += delegate(string q)
            {
                if (suppressQueryEvents) return;
                settings.LastSearch = q;
                RefreshSearchFromQuery(true);
            };
        }

        private void RelayoutFindPanel()
        {
            if (findPanel == null) return;
            if (findPanel.Visible) findPanel.Height = findPanel.PreferredPanelHeight;
            LayoutEditors();
        }

        private int FindFlags()
        {
            int flags = 0;
            if (findPanel.MatchCase) flags |= ScintillaControl.SCFIND_MATCHCASE;
            if (findPanel.WholeWord) flags |= ScintillaControl.SCFIND_WHOLEWORD;
            if (findPanel.RegexMode) flags |= ScintillaControl.SCFIND_REGEXP;
            return flags;
        }

        private void ShowFind(bool replace)
        {
            if (!HaveActiveEditor()) return;
            ScintillaControl ed = CommandDoc().Editor;
            string sel = "";
            if (ed.HasSelection)
            {
                int s = Math.Min(ed.SelectionStart, ed.SelectionEnd), e = Math.Max(ed.SelectionStart, ed.SelectionEnd);
                if (e - s <= 400)
                {
                    sel = ed.GetSelectedText();
                    if (sel.IndexOf('\n') >= 0 || sel.IndexOf('\r') >= 0) sel = "";
                }
            }

            bool wasVisible = findPanel.Visible;
            suppressQueryEvents = true;
            try
            {
                if (!wasVisible)
                {
                    findPanel.MatchCase = settings.FindMatchCase;
                    findPanel.WholeWord = settings.FindWholeWord;
                    findPanel.RegexMode = settings.FindRegex;
                }
                findPanel.SetReplaceMode(replace);
                if (!wasVisible)
                {
                    findPanel.PrepareOpen(replace, sel.Length > 0 ? sel : settings.LastSearch);
                    findPanel.Visible = true;
                    findPanel.Height = findPanel.PreferredPanelHeight;
                    LayoutEditors();
                    // FocusInput inside PrepareOpen ran while the panel was still invisible and had no effect.
                    if (replace) findPanel.FocusReplace(); else findPanel.FocusFind();
                }
                else
                {
                    if (sel.Length > 0) findPanel.Query = sel;
                    if (replace) findPanel.FocusReplace(); else findPanel.FocusFind();
                }
            }
            finally { suppressQueryEvents = false; }

            incrementalAnchor = Math.Min(ed.SelectionStart, ed.SelectionEnd);
            RefreshSearchFromQuery(true);
        }

        private void CloseFindPanel()
        {
            if (!findPanel.Visible) return;
            findPanel.Visible = false;
            settings.LastSearch = findPanel.Query;
            settings.LastReplace = findPanel.Replacement;
            settings.FindMatchCase = findPanel.MatchCase;
            settings.FindWholeWord = findPanel.WholeWord;
            settings.FindRegex = findPanel.RegexMode;
            LayoutEditors();
            FocusEditor();
        }

        private void RefreshSearchFromQuery(bool selectMatch)
        {
            if (!HaveActiveEditor()) return;
            ScintillaControl ed = CommandDoc().Editor;
            string q = findPanel.Query;
            if (string.IsNullOrEmpty(q))
            {
                lastMatchCount = 0; lastMatchIndex = -1; lastCountCapped = false;
                findPanel.ClearCount();
                return;
            }
            if (selectMatch)
            {
                int flags = FindFlags();
                int len = ed.Length;
                int anchor = Math.Max(0, Math.Min(len, incrementalAnchor));
                int p = ed.SearchInTarget(q, anchor, len, flags);
                if (p < 0 && anchor > 0) p = ed.SearchInTarget(q, 0, anchor, flags);
                if (p >= 0)
                {
                    int ms = ed.GetTargetStart(), me = ed.GetTargetEnd();
                    if (ed.SelectionStart != ms || ed.SelectionEnd != me)
                    {
                        ed.SetSel(ms, me);
                        ed.EnsureVisible(ed.LineFromPosition(ms));
                        ed.ScrollCaret();
                    }
                }
            }
            UpdateCountShown();
        }

        private void UpdateMatchCount()
        {
            lastMatchCount = 0; lastMatchIndex = -1; lastCountCapped = false;
            if (!HaveActiveEditor()) return;
            string q = findPanel.Query;
            if (string.IsNullOrEmpty(q)) return;
            ScintillaControl ed = CommandDoc().Editor;
            int flags = FindFlags();
            int len = ed.Length;
            int selStart = ed.SelectionStart, selEnd = ed.SelectionEnd;
            int from = 0;
            int guard = 0;
            while (from <= len && guard++ < 500000)
            {
                int p = ed.SearchInTarget(q, from, len, flags);
                if (p < 0) break;
                int ms = ed.GetTargetStart(), me = ed.GetTargetEnd();
                lastMatchCount++;
                if (selStart != selEnd && ms == selStart && me == selEnd) lastMatchIndex = lastMatchCount;
                if (lastMatchCount >= 20000) { lastCountCapped = true; break; }
                if (me > from) from = me;
                else
                {
                    if (ms >= len) break;
                    from = ms + 1;
                    // step over a UTF-8 continuation byte so the next search starts on a character boundary
                    while (from < len && (ed.GetCharAt(from) & 0xC0) == 0x80) from++;
                }
            }
        }

        private string FormatCount()
        {
            if (string.IsNullOrEmpty(findPanel.Query)) return "";
            if (lastMatchCount == 0) return "No results";
            if (lastCountCapped) return lastMatchIndex > 0 ? (lastMatchIndex + " of 20000+") : "20000+ matches";
            if (lastMatchIndex > 0) return lastMatchIndex + " of " + lastMatchCount;
            return lastMatchCount + (lastMatchCount == 1 ? " match" : " matches");
        }

        private void UpdateCountShown()
        {
            UpdateMatchCount();
            if (string.IsNullOrEmpty(findPanel.Query)) { findPanel.ClearCount(); return; }
            if (lastMatchCount == 0) findPanel.SetCount("No results", palette.Danger);
            else findPanel.SetCount(FormatCount(), palette.CountText);
        }

        private void FindNextFromPanel(bool backwards)
        {
            if (!HaveActiveEditor()) return;
            string q = findPanel.Query;
            if (string.IsNullOrEmpty(q)) { findPanel.FocusFind(); return; }
            SaveFindOptions();
            bool found = backwards ? FindPrevious(active, q) : FindNext(active, q);
            if (found) UpdateCountShown();
            else
            {
                UpdateCountShown();
                ShowToast("No matches for \"" + ShortenQuery(q) + "\"");
            }
        }

        private static string ShortenQuery(string q)
        {
            if (q.Length <= 24) return q;
            return q.Substring(0, 23) + "â€¦";
        }

        private void SaveFindOptions()
        {
            settings.FindMatchCase = findPanel.MatchCase;
            settings.FindWholeWord = findPanel.WholeWord;
            settings.FindRegex = findPanel.RegexMode;
            settings.LastSearch = findPanel.Query;
            settings.LastReplace = findPanel.Replacement;
        }

        /// <summary>Selects the next match searching forward from the end of the current selection (with wrap).</summary>
        private bool FindNext(Document doc, string q)
        {
            ScintillaControl ed = doc.Editor;
            int flags = FindFlags();
            int len = ed.Length;
            int selStart = ed.SelectionStart, selEnd = ed.SelectionEnd;
            int start = selStart != selEnd ? selEnd : ed.CurrentPos;
            if (start > len) start = len;
            int p = ed.SearchInTarget(q, start, len, flags);
            if (p < 0 && start > 0) p = ed.SearchInTarget(q, 0, start, flags);
            if (p < 0) return false;
            int ms = ed.GetTargetStart(), me = ed.GetTargetEnd();
            ed.SetSel(ms, me);
            ed.EnsureVisible(ed.LineFromPosition(ms));
            ed.ScrollCaret();
            return true;
        }

        /// <summary>Selects the previous match (the last match that starts before the current selection start), with wrap.</summary>
        private bool FindPrevious(Document doc, string q)
        {
            ScintillaControl ed = doc.Editor;
            int flags = FindFlags();
            int len = ed.Length;
            int selStart = ed.SelectionStart, selEnd = ed.SelectionEnd;
            int bound = selStart != selEnd ? Math.Min(selStart, selEnd) : ed.CurrentPos;
            int bestS = -1, bestE = -1;
            int from = 0, guard = 0;
            while (from <= len && guard++ < 500000)
            {
                int p = ed.SearchInTarget(q, from, len, flags);
                if (p < 0) break;
                int ms = ed.GetTargetStart(), me = ed.GetTargetEnd();
                if (ms >= bound) break;
                bestS = ms; bestE = me;
                if (me > from) from = me;
                else
                {
                    if (ms >= len) break;
                    from = ms + 1;
                    while (from < len && (ed.GetCharAt(from) & 0xC0) == 0x80) from++;
                }
            }
            if (bestS < 0)
            {
                // wrap to the last match in the document
                from = 0; guard = 0;
                while (from <= len && guard++ < 500000)
                {
                    int p = ed.SearchInTarget(q, from, len, flags);
                    if (p < 0) break;
                    int ms = ed.GetTargetStart(), me = ed.GetTargetEnd();
                    bestS = ms; bestE = me;
                    if (me > from) from = me;
                    else
                    {
                        if (ms >= len) break;
                        from = ms + 1;
                        while (from < len && (ed.GetCharAt(from) & 0xC0) == 0x80) from++;
                    }
                }
            }
            if (bestS < 0) return false;
            ed.SetSel(bestS, bestE);
            ed.EnsureVisible(ed.LineFromPosition(bestS));
            ed.ScrollCaret();
            return true;
        }

        private bool SelectionMatchesQuery(ScintillaControl ed, string q)
        {
            int s = ed.SelectionStart, e = ed.SelectionEnd;
            if (s == e) return false;
            if (findPanel.RegexMode)
            {
                int flags = FindFlags();
                int p = ed.SearchInTarget(q, s, e, flags);
                return p >= 0 && ed.GetTargetStart() == s && ed.GetTargetEnd() == e;
            }
            string selText = ed.GetSelectedText();
            string cmp = findPanel.MatchCase ? selText : selText.ToLowerInvariant();
            string qc = findPanel.MatchCase ? q : q.ToLowerInvariant();
            if (!string.Equals(cmp, qc, StringComparison.Ordinal)) return false;
            if (findPanel.WholeWord)
            {
                int len = ed.Length;
                if (s > 0 && IsWordByte(ed.GetCharAt(s - 1))) return false;
                if (e < len && IsWordByte(ed.GetCharAt(e))) return false;
            }
            return true;
        }

        private void ReplaceOne()
        {
            if (!HaveActiveEditor()) return;
            string q = findPanel.Query;
            if (string.IsNullOrEmpty(q)) { findPanel.FocusFind(); return; }
            SaveFindOptions();
            Document doc = active;
            ScintillaControl ed = doc.Editor;
            bool regex = findPanel.RegexMode;
            string repl = findPanel.Replacement;

            if (!SelectionMatchesQuery(ed, q))
            {
                if (!FindNext(doc, q)) ShowToast("No matches for \"" + ShortenQuery(q) + "\"");
                UpdateCountShown();
                return;
            }
            int ts = ed.SelectionStart, te = ed.SelectionEnd;
            ed.BeginUndoAction();
            ed.SetTarget(ts, te);
            int newLen = ed.ReplaceTarget(regex ? (te - ts) : -1, repl, regex);
            ed.EndUndoAction();
            int after = ts + Math.Max(0, newLen);
            if (after > ed.Length) after = ed.Length;
            ed.SetSel(after, after);
            // select the next match after the replacement
            if (!FindNext(doc, q)) ed.SetSel(after, after);
            UpdateCountShown();
            ShowToast("Replaced 1 occurrence");
        }

        private void ReplaceAll()
        {
            if (!HaveActiveEditor()) return;
            string q = findPanel.Query;
            if (string.IsNullOrEmpty(q)) { findPanel.FocusFind(); return; }
            SaveFindOptions();
            Document doc = active;
            ScintillaControl ed = doc.Editor;
            int flags = FindFlags();
            bool regex = findPanel.RegexMode;
            string repl = findPanel.Replacement;
            int count = 0;
            int from = 0;
            int origSelStart = Math.Min(ed.SelectionStart, ed.SelectionEnd);
            int guard = 0;
            ed.BeginUndoAction();
            try
            {
                while (from <= ed.Length && guard++ < 500000)
                {
                    int p = ed.SearchInTarget(q, from, ed.Length, flags);
                    if (p < 0) break;
                    int ts = ed.GetTargetStart(), te = ed.GetTargetEnd();
                    int newLen = ed.ReplaceTarget(regex ? (te - ts) : -1, repl, regex);
                    count++;
                    int next;
                    if (te == ts && newLen == 0)
                    {
                        // zero-length match with empty replacement: step one character forward to guarantee progress
                        if (ts >= ed.Length) break;
                        next = ts + 1;
                        while (next < ed.Length && (ed.GetCharAt(next) & 0xC0) == 0x80) next++;
                    }
                    else next = ts + Math.Max(0, newLen);
                    if (count >= 100000) break;
                    from = next;
                }
            }
            finally { ed.EndUndoAction(); }
            int pos = Math.Min(origSelStart, ed.Length);
            ed.SetSel(pos, pos);
            ed.EnsureVisible(ed.LineFromPosition(pos));
            UpdateCountShown();
            if (count > 0) ShowToast("Replaced " + count + (count == 1 ? " occurrence" : " occurrences"));
            else ShowToast("No matches found");
        }

        // =====================================================================================
        //  Help
        // =====================================================================================

        private void ShowShortcuts()
        {
            string text =
                "File\r\n" +
                "  Ctrl+N   New tab          Ctrl+Shift+N   New window\r\n" +
                "  Ctrl+O   Open             Ctrl+S         Save\r\n" +
                "  Ctrl+Shift+S   Save as    Ctrl+W / Ctrl+F4   Close tab\r\n" +
                "  Ctrl+P   Print            Ctrl+Shift+F   Search in Files\r\n\r\n" +
                "Editing\r\n" +
                "  Ctrl+Z / Ctrl+Y   Undo / Redo      Ctrl+A / C / X / V   Select all / Copy / Cut / Paste\r\n" +
                "  Ctrl+D   Duplicate line   Ctrl+Shift+D   Delete line\r\n" +
                "  Alt+Up / Alt+Down   Move line(s)     Ctrl+/   Toggle comment\r\n" +
                "  Ctrl+Shift+U / Ctrl+U   Uppercase / Lowercase selection\r\n" +
                "  Ctrl+G   Go to line       F5   Insert time and date\r\n" +
                "  Tab / Shift+Tab   Indent / Outdent selection\r\n\r\n" +
                "Search\r\n" +
                "  Ctrl+F   Find             Ctrl+H   Find and replace\r\n" +
                "  F3 / Shift+F3   Next / previous match\r\n" +
                "  Enter / Shift+Enter (in Find)   Next / previous    Esc   Close find\r\n" +
                "  Ctrl+Alt+Enter (in Replace)   Replace all\r\n\r\n" +
                "View & tabs\r\n" +
                "  Ctrl+Plus / Ctrl+Minus / Ctrl+0   Zoom in / out / reset (per tab; also Ctrl+Mouse wheel)\r\n" +
                "  Ctrl+Tab / Ctrl+Shift+Tab   Next / previous tab\r\n" +
                "  Ctrl+\\   Toggle split view      Alt+F / E / V / O / L / H   Open menus\r\n" +
                "  Ctrl+,   Settings";
            MessageDialog.Info(this, palette, "Keyboard shortcuts â€” Notepad 11", text, 0, "Close");
        }

        private void ShowAbout()
        {
            string text =
                "Notepad 11 for Windows\r\n" +
                "A lightweight native tabbed text and code editor. Version 1.2.0.\r\n\r\n" +
                "Created by mk (mohith-krishnaa) â€” https://github.com/mohith-krishnaa\r\n\r\n" +
                "Editor engine: Scintilla 5.7 and Lexilla 5.7 (https://www.scintilla.org), BSD-style licence.\r\n" +
                "Built with the .NET Framework 4 Windows Forms.\r\n\r\n" +
                "Your settings and session are stored in:\r\n" +
                AppSettings.AppDataDir + "\r\n\r\n" +
                "Saving writes directly to the file you choose, on any drive or folder.\r\n" +
                "No telemetry, no internet connection required.";
            MessageDialog.Info(this, palette, "About Notepad 11", text, 0, "Close");
        }
    }
}


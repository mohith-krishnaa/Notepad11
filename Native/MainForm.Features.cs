using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Notepad11
{
    public sealed partial class MainForm
    {
        // =====================================================================================
        //  v1.2: autosave, brace highlighting, split view, Markdown preview, update check,
        //  search-in-files, printing helpers
        // =====================================================================================

        // ---------- autosave ----------

        private void ScheduleAutoSave()
        {
            if (!settings.AutoSave || closing) return;
            autoSaveTimer.Stop();
            autoSaveTimer.Interval = Math.Max(1, settings.AutoSaveDelaySec) * 1000;
            autoSaveTimer.Start();
        }

        /// <summary>Writes every dirty named document silently (no dialogs, no toasts); untitled tabs keep relying on session restore.</summary>
        private void AutoSaveAllDirty()
        {
            List<Document> all = new List<Document>();
            all.AddRange(docs);
            if (secondaryDoc != null) all.Add(secondaryDoc);
            foreach (Document d in all)
            {
                if (d == null || d.Editor == null || d.Editor.IsDisposed) continue;
                if (string.IsNullOrEmpty(d.FilePath)) continue;
                if (!d.Editor.GetModify()) continue;
                try
                {
                    string text = FileCodec.NormalizeEol(d.Editor.GetText(), d.EolMode);
                    if (FileCodec.IsLossy(text, d.Encoding)) continue; // never silently lose characters
                    byte[] bytes = FileCodec.Encode(text, d.Encoding);
                    FileCodec.WriteFileAtomic(d.FilePath, bytes);
                    d.Editor.SetSavePoint();
                }
                catch { }
            }
            UpdateTabs();
            UpdateWindowTitle();
        }

        // ---------- brace highlighting ----------

        private void UpdateBraceHighlight(Document doc)
        {
            if (doc == null || doc.Editor == null || doc.Editor.IsDisposed) return;
            ScintillaControl ed = doc.Editor;
            int pos = ed.CurrentPos;
            if (pos <= 0 || pos > ed.Length) { ed.BraceHighlight(-1, -1); return; }
            int match = ed.BraceMatch(pos - 1);
            if (match < 0) { ed.BraceHighlight(pos - 1, pos - 1); return; }
            ed.BraceHighlight(pos - 1, match);
        }

        // ---------- split view ----------

        private bool SplitOpen { get { return splitContainer.Visible; } }

        private void ApplySplitView(bool on, bool focusSecondary)
        {
            settings.SplitView = on;
            splitContainer.Visible = on;
            if (on)
            {
                FileInfo fi = null;
                try { fi = new FileInfo(Application.ExecutablePath); } catch { }
                // primary editor lives in Panel1 while split is open
                if (active != null && active.Editor != null && !active.Editor.IsDisposed)
                {
                    NativeMethods.SetParent(active.Editor.Handle, splitContainer.Panel1.Handle);
                }
                if (secondaryDoc == null)
                {
                    string path = pendingSecondary;
                    if (string.IsNullOrEmpty(path) && active != null) path = active.FilePath ?? "";
                    if (!string.IsNullOrEmpty(path) && File.Exists(path))
                    {
                        OpenSecondaryFile(path, pendingSecondaryCaret);
                    }
                    else
                    {
                        secondaryDoc = CreateDocument("", "", TextEncodingKind.Utf8, settings.DefaultEol, Languages.PlainText, false, 0, 0, 0, true, settings.Zoom, true, active);
                    }
                }
                else if (secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
                {
                    NativeMethods.SetParent(secondaryDoc.Editor.Handle, splitContainer.Panel2.Handle);
                    NativeMethods.ShowWindow(secondaryDoc.Editor.Handle, NativeMethods.SW_SHOW);
                }
                pendingSecondary = "";
                pendingSecondaryCaret = 0;
            }
            else
            {
                if (active != null && active.Editor != null && !active.Editor.IsDisposed)
                {
                    NativeMethods.SetParent(active.Editor.Handle, editorHost.Handle);
                }
                if (secondaryDoc != null && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
                {
                    NativeMethods.ShowWindow(secondaryDoc.Editor.Handle, NativeMethods.SW_HIDE);
                }
            }
            LayoutEditors();
            if (focusSecondary && on && secondaryDoc != null && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
            {
                NativeMethods.SetFocus(secondaryDoc.Editor.Handle);
            }
            else if (active != null)
            {
                FocusEditor();
            }
            try { settings.Save(); } catch { }
        }

        /// <summary>Opens a file into the secondary pane (reusing the pane document when possible).</summary>
        private Document OpenSecondaryFile(string path, int caret)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            LoadedFile lf;
            try { lf = FileCodec.ReadFile(path); }
            catch { return null; }

            if (secondaryDoc != null && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
            {
                // reuse the pane editor: load fresh content and mark clean
                LanguageDef lang2 = Languages.Detect(path, FirstLineOf(lf.Text));
                secondaryDoc.FilePath = path;
                secondaryDoc.Encoding = lf.Encoding;
                secondaryDoc.EolMode = lf.EolMode;
                secondaryDoc.Language = lang2;
                secondaryDoc.LanguageManual = false;
                secondaryDoc.Editor.SetEolMode(lf.EolMode);
                secondaryDoc.Editor.SetLexer(lang2);
                secondaryDoc.Editor.ApplyAppearance(palette, settings, lang2, secondaryDoc.Zoom);
                secondaryDoc.Editor.SetText(FileCodec.NormalizeEol(lf.Text, lf.EolMode));
                secondaryDoc.Editor.EmptyUndoBuffer();
                secondaryDoc.Editor.SetSavePoint();
                secondaryDoc.StatsValid = false;
                int c = Math.Max(0, Math.Min(secondaryDoc.Editor.Length, caret));
                secondaryDoc.Editor.SetSel(c, c);
                return secondaryDoc;
            }

            LanguageDef lang = Languages.Detect(path, FirstLineOf(lf.Text));
            return CreateDocument(path, lf.Text, lf.Encoding, lf.EolMode, lang, false, caret, caret, 0, true, settings.Zoom, true, active);
        }

        private void OpenSecondaryDialog()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Open in split pane";
                dlg.Filter = Languages.FileDialogFilter();
                dlg.CheckFileExists = true;
                if (secondaryDoc != null && !string.IsNullOrEmpty(secondaryDoc.FilePath))
                {
                    try { dlg.InitialDirectory = Path.GetDirectoryName(secondaryDoc.FilePath); } catch { }
                }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                Document d = OpenSecondaryFile(dlg.FileName, 0);
                if (d != null)
                {
                    settings.SplitView = true;
                    splitContainer.Visible = true;
                    LayoutEditors();
                    ShowToast("Opened in split pane: " + Path.GetFileName(dlg.FileName));
                }
            }
            FocusEditor();
        }

        // ---------- Markdown preview ----------

        private bool IsMarkdown(Document d)
        {
            return d != null && d.Language != null && d.Language.Id == "markdown";
        }

        private void RefreshPreviewVisibility()
        {
            bool show = settings.PreviewPane && IsMarkdown(active);
            previewSplit.Visible = show;
            previewBrowser.Visible = show;
            if (show) RenderPreview();
        }

        private void ApplyPreview(bool on, bool save)
        {
            settings.PreviewPane = on;
            RefreshPreviewVisibility();
            LayoutEditors();
            if (save) { try { settings.Save(); } catch { } }
            if (!on) FocusEditor();
        }

        private void RenderPreview()
        {
            try
            {
                if (active == null || active.Editor == null || active.Editor.IsDisposed) return;
                string md = active.Editor.GetTextLf();
                string html = Markdown.ToHtml(md);
                previewBrowser.DocumentText = html;
            }
            catch { }
        }

        // ---------- printing ----------

        private void PrintActive()
        {
            Document d = CommandDoc();
            if (d == null) return;
            bool ok = Printer.PrintDocument(this, d.Editor, DisplayTitle(d));
            FocusEditor();
            if (ok) ShowToast("Sent to printer");
        }

        // ---------- update checker ----------

        private void MaybeCheckUpdatesOnStartup()
        {
            if (updateCheckDone) return;
            updateCheckDone = true;
            if (!settings.CheckUpdatesOnStartup) return;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (string.Equals(settings.LastUpdateCheck, today, StringComparison.OrdinalIgnoreCase)) return;
            settings.LastUpdateCheck = today;
            try { settings.Save(); } catch { }
            UpdateChecker.CheckAsync(this, delegate(string newerTag)
            {
                if (!string.IsNullOrEmpty(newerTag))
                    ShowToast("Notepad 11 " + newerTag + " is available — Help → Check for updates");
            });
        }

        private void CheckForUpdatesManual()
        {
            ShowToast("Checking for updates…");
            UpdateChecker.CheckAsync(this, delegate(string newerTag)
            {
                if (!string.IsNullOrEmpty(newerTag))
                {
                    string msg = "Notepad 11 " + newerTag + " is available.\n\nYou have " + UpdateChecker.CurrentVersion() + ".\n\nOpen the download page now?";
                    bool go = MessageDialog.Info(this, palette, "Update available", msg, 1, "Download");
                    if (go)
                    {
                        try { Process.Start(UpdateChecker.ReleasesUrl + "/tag/" + newerTag); } catch { }
                    }
                }
                else
                {
                    ShowToast("You're up to date (Notepad 11 " + UpdateChecker.CurrentVersion() + ")");
                }
                FocusEditor();
            });
        }

        // ---------- search in files ----------

        private void ShowSearchInFiles()
        {
            string folder = "";
            if (active != null && !string.IsNullOrEmpty(active.FilePath))
            {
                try { folder = Path.GetDirectoryName(active.FilePath) ?? ""; } catch { }
            }
            if (string.IsNullOrEmpty(folder)) folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            string query = settings.LastSearch ?? "";
            string initial = string.IsNullOrEmpty(query) ? "" : query;

            using (SearchInFilesForm f = new SearchInFilesForm(palette, folder, initial))
            {
                if (f.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(f.ChosenPath))
                {
                    Document opened = OpenFile(f.ChosenPath);
                    if (opened != null && opened.Editor != null && !opened.Editor.IsDisposed)
                    {
                        int line = Math.Max(0, f.ChosenLine);
                        opened.Editor.GotoLine(line);
                    }
                }
            }
            FocusEditor();
        }
    }

    internal sealed class SearchHit
    {
        public string Path;
        public int Line;
        public string Text;
    }

    /// <summary>Search-in-Files dialog: searches a folder tree for a literal string and lists hits.</summary>
    public sealed class SearchInFilesForm : ThemedDialog
    {
        private readonly PlaceholderBox queryBox = new PlaceholderBox();
        private readonly PlaceholderBox folderBox = new PlaceholderBox();
        private readonly ListView hits = new ListView();
        private readonly List<SearchHit> hitList = new List<SearchHit>();
        private readonly Label statusLbl = new Label();
        private bool searching;

        public string ChosenPath = "";
        public int ChosenLine = -1;

        public SearchInFilesForm(ThemePalette p, string initialFolder, string initialQuery)
            : base(p, "Search in Files — Notepad 11")
        {
            int w = Ui.S(640);
            int pad = Ui.S(18);
            int y = pad;

            Label t = new Label();
            t.Text = "Search in Files";
            t.Font = new Font(Ui.PickUiFont(), 13f, FontStyle.Bold);
            t.ForeColor = p.Text;
            t.BackColor = Color.Transparent;
            t.AutoSize = false;
            t.SetBounds(pad, y, w - pad * 2, Ui.S(26));
            Controls.Add(t);
            y += Ui.S(36);

            queryBox.Placeholder = "Text to find";
            queryBox.SetPalette(p);
            queryBox.BackColor = p.DialogBg;
            queryBox.SetBounds(pad, y, w - pad * 2 - Ui.S(110), Ui.S(32));
            queryBox.Value = initialQuery ?? "";
            queryBox.LayoutInput();
            Controls.Add(queryBox);

            FlatButton searchBtn = new FlatButton();
            searchBtn.Text = "Search";
            searchBtn.Accent = true;
            searchBtn.Subtle = false;
            searchBtn.Palette = p;
            searchBtn.BackColor = p.DialogBg;
            searchBtn.SetBounds(w - pad - Ui.S(96), y, Ui.S(96), Ui.S(32));
            searchBtn.Click += delegate { RunSearch(); };
            Controls.Add(searchBtn);
            y += Ui.S(40);

            folderBox.Placeholder = "Folder";
            folderBox.SetPalette(p);
            folderBox.BackColor = p.DialogBg;
            folderBox.SetBounds(pad, y, w - pad * 2 - Ui.S(110), Ui.S(32));
            folderBox.Value = initialFolder ?? "";
            folderBox.LayoutInput();
            Controls.Add(folderBox);

            FlatButton browseBtn = new FlatButton();
            browseBtn.Text = "Browse…";
            browseBtn.Subtle = false;
            browseBtn.Palette = p;
            browseBtn.BackColor = p.DialogBg;
            browseBtn.SetBounds(w - pad - Ui.S(96), y, Ui.S(96), Ui.S(32));
            browseBtn.Click += delegate
            {
                using (FolderBrowserDialog fb = new FolderBrowserDialog())
                {
                    fb.Description = "Folder to search";
                    if (!string.IsNullOrEmpty(folderBox.Value)) fb.SelectedPath = folderBox.Value;
                    if (fb.ShowDialog(this) == DialogResult.OK)
                    {
                        folderBox.Value = fb.SelectedPath;
                        folderBox.LayoutInput();
                    }
                }
            };
            Controls.Add(browseBtn);
            y += Ui.S(42);

            hits.View = View.Details;
            hits.FullRowSelect = true;
            hits.GridLines = false;
            hits.HideSelection = false;
            hits.BackColor = p.InputBg;
            hits.ForeColor = p.InputFg;
            hits.Font = new Font(Ui.PickUiFont(), 9.5f);
            hits.Columns.Add("File", Ui.S(240));
            hits.Columns.Add("Line", Ui.S(50));
            hits.Columns.Add("Match", Ui.S(300));
            hits.SetBounds(pad, y, w - pad * 2, Ui.S(220));
            hits.DoubleClick += delegate { AcceptSelection(); };
            Controls.Add(hits);
            y += Ui.S(228);

            statusLbl.Text = "";
            statusLbl.ForeColor = p.TextMuted;
            statusLbl.BackColor = Color.Transparent;
            statusLbl.AutoSize = false;
            statusLbl.SetBounds(pad, y, w - pad * 2, Ui.S(20));
            Controls.Add(statusLbl);
            y += Ui.S(26);

            int btnH = Ui.S(32);
            FlatButton openBtn = new FlatButton();
            openBtn.Text = "Open";
            openBtn.Accent = true;
            openBtn.Subtle = false;
            openBtn.Palette = p;
            openBtn.BackColor = p.DialogBg;
            openBtn.SetBounds(w - pad - Ui.S(96), y, Ui.S(96), btnH);
            openBtn.Click += delegate { AcceptSelection(); };
            Controls.Add(openBtn);

            FlatButton cancel = new FlatButton();
            cancel.Text = "Close";
            cancel.Subtle = false;
            cancel.Palette = p;
            cancel.BackColor = p.DialogBg;
            cancel.SetBounds(w - pad - Ui.S(96) - Ui.S(8) - Ui.S(96), y, Ui.S(96), btnH);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            ClientSize = new Size(w, y + btnH + pad);

            queryBox.KeyDownEx += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; RunSearch(); }
                else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; DialogResult = DialogResult.Cancel; Close(); }
            };
        }

        private void AcceptSelection()
        {
            if (hits.SelectedIndices.Count == 0) return;
            int idx = hits.SelectedIndices[0];
            if (idx < 0 || idx >= hitList.Count) return;
            ChosenPath = hitList[idx].Path;
            ChosenLine = hitList[idx].Line;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void RunSearch()
        {
            if (searching) return;
            string q = queryBox.Value ?? "";
            string folder = folderBox.Value ?? "";
            if (string.IsNullOrWhiteSpace(q)) { statusLbl.Text = "Enter text to find first."; return; }
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder)) { statusLbl.Text = "Choose an existing folder first."; return; }

            searching = true;
            hits.Items.Clear();
            hitList.Clear();
            statusLbl.Text = "Searching…";

            Thread worker = new Thread((ThreadStart)delegate
            {
                List<SearchHit> found = new List<SearchHit>();
                try { SearchFolder(folder, q, found, 0); }
                catch { }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        searching = false;
                        hitList.AddRange(found);
                        foreach (SearchHit h in found)
                        {
                            ListViewItem it = new ListViewItem(h.Path);
                            it.SubItems.Add((h.Line + 1).ToString());
                            it.SubItems.Add(TrimLine(h.Text));
                            hits.Items.Add(it);
                            if (hits.Items.Count >= 1000) break;
                        }
                        statusLbl.Text = found.Count == 0 ? "No matches found."
                            : found.Count + (found.Count == 1 ? " match" : " matches") + (found.Count >= 1000 ? " (first 1000 shown)" : "");
                    }));
                }
                catch { }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private static string TrimLine(string s)
        {
            if (s == null) return "";
            s = s.Trim();
            if (s.Length > 90) s = s.Substring(0, 87) + "…";
            return s;
        }

        private static readonly string[] SkipDirs = new string[] { ".git", "node_modules", "bin", "obj", ".vs", "__pycache__" };

        private void SearchFolder(string root, string query, List<SearchHit> found, int depth)
        {
            if (depth > 6 || found.Count >= 1000) return;
            string[] files;
            try { files = Directory.GetFiles(root); }
            catch { return; }
            foreach (string file in files)
            {
                if (found.Count >= 1000) return;
                try
                {
                    FileInfo fi = new FileInfo(file);
                    if (fi.Length > 2 * 1024 * 1024) continue;
                    string text;
                    try { text = File.ReadAllText(file, Encoding.UTF8); }
                    catch { continue; }
                    if (text.IndexOf('\0') >= 0) continue; // binary-ish
                    string[] lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            found.Add(new SearchHit { Path = file, Line = i, Text = lines[i] });
                            if (found.Count >= 1000) return;
                        }
                    }
                }
                catch { }
            }
            string[] dirs;
            try { dirs = Directory.GetDirectories(root); }
            catch { return; }
            foreach (string d in dirs)
            {
                string name = Path.GetFileName(d);
                bool skip = false;
                foreach (string s in SkipDirs) if (string.Equals(name, s, StringComparison.OrdinalIgnoreCase)) { skip = true; break; }
                if (skip) continue;
                SearchFolder(d, query, found, depth + 1);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            queryBox.FocusInput();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }
}

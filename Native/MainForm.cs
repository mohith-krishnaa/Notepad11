using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Panel that hosts the native Scintilla windows and forwards their WM_NOTIFY messages.</summary>
    public sealed class EditorHost : Panel
    {
        public delegate bool NotifyHandlerDelegate(ref Message m);
        public NotifyHandlerDelegate NotifyHandler;

        public EditorHost()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_NOTIFY && NotifyHandler != null)
            {
                try { NotifyHandler(ref m); }
                catch { }
            }
            base.WndProc(ref m);
        }
    }

    public sealed partial class MainForm : Form
    {
        public sealed class Document
        {
            public ScintillaControl Editor;
            public string FilePath = "";
            public TextEncodingKind Encoding = TextEncodingKind.Utf8;
            public int EolMode = ScintillaControl.SC_EOL_CRLF;
            public LanguageDef Language;
            public bool LanguageManual = false;
            public int UntitledNumber = 0;
            public int CharCount = 0;
            public long WordCount = 0;
            public bool StatsValid = false;
            // v1.2: per-tab zoom, autosave state, split-pane classification
            public int Zoom;
            public bool AutoSaveSeenDirty;
            public bool IsSecondary;
            public Document Owner; // for secondary docs: the primary tab they belong to
        }

        // ---- core state
        private readonly AppSettings settings;
        private ThemePalette palette;
        private readonly List<Document> docs = new List<Document>();
        private Document active;
        private int nextUntitled = 0;
        private bool closing = false;
        private bool sessionDirty = false;
        private bool firstRun = false;
        private readonly string[] startupArgs;

        // ---- controls
        private TabStrip tabs;
        private MenuBarControl menuBar;
        private FindPanel findPanel;
        private StatusBarControl status;
        private EditorHost editorHost;
        private Toast toast;

        // ---- timers
        private readonly Timer statsTimer = new Timer();
        private readonly Timer sessionTimer = new Timer();
        private readonly Timer autoSaveTimer = new Timer(); // v1.2 autosave debounce

        // ---- v1.2 panes
        private SplitContainer splitContainer;
        private WebBrowser previewBrowser;
        private SplitContainer previewSplit;
        private Document secondaryDoc; // document shown in the split pane's Panel2 (belongs to `active`)
        private string pendingSecondary = "";
        private int pendingSecondaryCaret;
        private bool updateCheckDone;

        // ---- find state

        private int incrementalAnchor = 0;
        private bool suppressQueryEvents = false;
        private int lastMatchCount = 0;
        private int lastMatchIndex = -1;
        private bool lastCountCapped = false;

        // ---- filter
        private EditorKeyFilter keyFilter;

        private readonly bool listenForFiles;

        public MainForm(string[] args, bool listenForFiles)
        {
            this.listenForFiles = listenForFiles;
            startupArgs = args ?? new string[0];
            firstRun = !File.Exists(AppSettings.SettingsPath);
            settings = AppSettings.Load();
            settings.Normalize();
            palette = settings.ResolveTheme();

            Text = "Notepad 11";
            Icon = AppIcon.Get();
            Font = new Font(Ui.PickUiFont(), 9f);
            AutoScaleMode = AutoScaleMode.None;
            BackColor = palette.WindowBg;
            ForeColor = palette.Text;
            KeyPreview = false;
            DoubleBuffered = true;
            MinimumSize = new Size(Ui.S(520), Ui.S(360));

            // ---- controls: added so docking gives [tabs][menu][find][editor][status]
            editorHost = new EditorHost();
            editorHost.Dock = DockStyle.None;
            editorHost.BackColor = palette.EditorBg;
            editorHost.NotifyHandler = HandleNotify;

            findPanel = new FindPanel();
            findPanel.Dock = DockStyle.None;
            findPanel.Visible = false;
            findPanel.SetPalette(palette);
            findPanel.PreferredHeightChanged += delegate { RelayoutFindPanel(); };
            WireFindPanel();

            menuBar = new MenuBarControl();
            menuBar.Dock = DockStyle.None;
            menuBar.Height = Ui.S(30);
            menuBar.SetPalette(palette);
            menuBar.BuildMenu = BuildMenu;
            menuBar.AfterMenuClosed = AfterMenuClosed;

            tabs = new TabStrip();
            tabs.Dock = DockStyle.None;
            tabs.Height = Ui.S(38);
            tabs.SetPalette(palette);

            status = new StatusBarControl();
            status.Dock = DockStyle.Bottom;
            status.Height = Ui.S(28);
            status.SetPalette(palette);
            status.Visible = settings.ShowStatusBar;

            toast = new Toast();
            toast.SetPalette(palette);
            editorHost.Controls.Add(toast);

            // ---- v1.2: split-pane container + Markdown preview browser (children of editorHost)
            splitContainer = new SplitContainer();
            splitContainer.Dock = DockStyle.Fill;
            splitContainer.Orientation = Orientation.Vertical;
            splitContainer.SplitterWidth = Math.Max(3, Ui.S(5));
            splitContainer.IsSplitterFixed = false;
            splitContainer.BackColor = palette.Border;
            splitContainer.Visible = false;
            editorHost.Controls.Add(splitContainer);

            previewSplit = new SplitContainer();
            previewSplit.Dock = DockStyle.Fill;
            previewSplit.Orientation = Orientation.Vertical;
            previewSplit.SplitterWidth = Math.Max(3, Ui.S(5));
            previewSplit.BackColor = palette.Border;
            previewSplit.Visible = false;
            editorHost.Controls.Add(previewSplit);

            previewBrowser = new WebBrowser();
            previewBrowser.Dock = DockStyle.Fill;
            previewBrowser.IsWebBrowserContextMenuEnabled = false;
            previewBrowser.ScriptErrorsSuppressed = true;
            previewBrowser.BackColor = palette.EditorBg;
            previewBrowser.Visible = false;
            previewSplit.Panel2.Controls.Add(previewBrowser);

            // splitter positions are captured on close (CapturePaneSettings), not via SplitterMoved:
            // reading SplitterDistance inside that event can throw during early layout.

            Controls.Add(editorHost);
            Controls.Add(findPanel);
            Controls.Add(menuBar);
            Controls.Add(tabs);
            Controls.Add(status);
            // Chrome (tabs / menu / find / editor) is positioned explicitly by LayoutChrome:
            // WinForms top-docking depends on z-order and proved unreliable with the initially-hidden find panel.

            tabs.TabClicked += delegate(int i) { if (i >= 0 && i < docs.Count) Activate(docs[i]); };
            tabs.TabCloseClicked += delegate(int i) { if (i >= 0 && i < docs.Count) CloseTab(docs[i]); };
            tabs.TabMiddleClicked += delegate(int i) { if (i >= 0 && i < docs.Count) CloseTab(docs[i]); };
            tabs.TabContextRequested += ShowTabContextMenu;
            tabs.NewTabClicked += delegate { NewTab(); };

            editorHost.Resize += delegate { LayoutEditors(); };

            statsTimer.Interval = 220;
            statsTimer.Tick += delegate { statsTimer.Stop(); RecomputeStats(); };

            autoSaveTimer.Tick += delegate
            {
                autoSaveTimer.Stop();
                if (settings.AutoSave && !closing) AutoSaveAllDirty();
            };

            // v1.2: drag-and-drop files onto the window
            AllowDrop = true;
            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    foreach (string f in files) OpenFile(f);
                }
            };

            sessionTimer.Interval = 15000;
            sessionTimer.Tick += delegate
            {
                if (sessionDirty && settings.RestoreTabs) { sessionDirty = false; SaveSessionNow(); }
            };
            sessionTimer.Start();

            // ---- window placement
            if (settings.RememberWindow && settings.WindowX > -100000 && settings.WindowY > -100000 && settings.WindowX != -1 &&
                IsRectangleOnAnyScreen(new Rectangle(settings.WindowX, settings.WindowY, settings.WindowW, settings.WindowH)))
            {
                StartPosition = FormStartPosition.Manual;
                Bounds = new Rectangle(settings.WindowX, settings.WindowY, settings.WindowW, settings.WindowH);
                if (settings.WindowMaximized) WindowState = FormWindowState.Maximized;
            }
            else
            {
                StartPosition = FormStartPosition.CenterScreen;
                Size = new Size(Ui.S(settings.WindowW), Ui.S(settings.WindowH));
            }

            LayoutChrome();
            ApplyWindowChrome();
            UpdateWindowTitle();
            UpdateTabs();
            UpdateStatusLight();
        }

        private static bool IsRectangleOnAnyScreen(Rectangle r)
        {
            foreach (Screen s in Screen.AllScreens)
            {
                Rectangle inter = Rectangle.Intersect(s.WorkingArea, r);
                if (inter.Width >= 120 && inter.Height >= 80) return true;
            }
            return false;
        }

        // =====================================================================================
        //  Window lifecycle
        // =====================================================================================

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChrome();
            LayoutEditors();
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowChrome();
            keyFilter = new EditorKeyFilter(this);
            Application.AddMessageFilter(keyFilter);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (startupArgs.Length > 0)
            {
                List<string> files = new List<string>();
                foreach (string a in startupArgs)
                {
                    if (string.IsNullOrWhiteSpace(a)) continue;
                    string p = a.Trim().Trim('"');
                    try { p = Path.GetFullPath(p); } catch { }
                    if (File.Exists(p)) files.Add(p);
                }
                if (files.Count > 0)
                {
                    foreach (string f in files) OpenFile(f);
                }
                else if (settings.RestoreTabs) RestoreSession();
            }
            else if (settings.RestoreTabs)
            {
                RestoreSession();
            }

            if (docs.Count == 0)
            {
                if (firstRun && settings.ShowWelcome && startupArgs.Length == 0) NewWelcomeTab();
                else NewTab();
            }
            // v1.2: restore pane state from settings
            if (settings.SplitView) ApplySplitView(true, false);
            if (settings.PreviewPane && active != null && active.Language != null && active.Language.Id == "markdown") ApplyPreview(true, false);
            else RefreshPreviewVisibility();
            LayoutEditors();
            FocusEditor();
            if (listenForFiles) StartInstanceServer();
            RefreshJumpList();
            MaybeCheckUpdatesOnStartup();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!closing)
            {
                closing = true;
                bool ok = ConfirmCloseAll();
                if (!ok)
                {
                    closing = false;
                    e.Cancel = true;
                    return;
                }
                // capture window state before saving
                CaptureWindowBounds();
                CapturePaneSettings();
                settings.Save();
                if (settings.RestoreTabs)
                {
                    SaveSessionNow();
                }
                else
                {
                    SessionStore.Delete();
                }
            }
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { Application.RemoveMessageFilter(keyFilter); } catch { }
            statsTimer.Stop(); sessionTimer.Stop(); autoSaveTimer.Stop();
            foreach (Document d in docs)
            {
                try { d.Editor.Dispose(); } catch { }
            }
            docs.Clear();
            if (secondaryDoc != null) { try { secondaryDoc.Editor.Dispose(); } catch { } secondaryDoc = null; }
            base.OnFormClosed(e);
        }

        private void CapturePaneSettings()
        {
            try
            {
                settings.SplitView = splitContainer.Visible;
                if (splitContainer.Visible && splitContainer.Width > Ui.S(160) + Ui.S(160) + splitContainer.SplitterWidth)
                    settings.SplitterX = splitContainer.SplitterDistance;
                settings.PreviewPane = previewSplit.Visible;
                if (previewSplit.Visible && previewSplit.Width > Ui.S(160) + Ui.S(180) + previewSplit.SplitterWidth)
                    settings.PreviewWidth = previewSplit.SplitterDistance;
            }
            catch { }
        }

        private void CaptureWindowBounds()
        {
            if (!settings.RememberWindow) return;
            if (WindowState == FormWindowState.Normal)
            {
                settings.WindowX = Bounds.X; settings.WindowY = Bounds.Y;
                settings.WindowW = Bounds.Width; settings.WindowH = Bounds.Height;
                settings.WindowMaximized = false;
            }
            else if (WindowState == FormWindowState.Maximized)
            {
                Rectangle rb = RestoreBounds;
                settings.WindowX = rb.X; settings.WindowY = rb.Y;
                settings.WindowW = rb.Width; settings.WindowH = rb.Height;
                settings.WindowMaximized = true;
            }
        }

        private void ApplyWindowChrome()
        {
            BackColor = palette.WindowBg;
            ForeColor = palette.Text;
            if (IsHandleCreated) ThemedDialog.ApplyTitleBarTheme(this, palette);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WM_SETTINGCHANGE)
            {
                base.WndProc(ref m);
                if (settings.Theme == "system")
                {
                    ThemePalette np = settings.ResolveTheme();
                    if (np.Id != palette.Id) ApplyPalette(np);
                }
                return;
            }
            if (m.Msg == 0x0104 /* WM_SYSKEYDOWN */ && keyFilter != null)
            {
                // Alt+letter mnemonics while an editor has focus
                int vk = (int)m.WParam & 0xFFFF;
                if (vk >= 'A' && vk <= 'Z' && (Control.ModifierKeys & Keys.Control) == 0 && active != null && IsEditorHandle(m.LParam) == false)
                {
                    int sc = (int)((long)m.LParam & 0xFFFF);
                    if ((sc & 0x20000000) == 0) // not an extended key
                    {
                        if (menuBar.OpenByMnemonic((char)vk)) return;
                    }
                }
            }
            base.WndProc(ref m);
        }

        /// <summary>Applies a new palette/settings to all controls and editors.</summary>
        private void ApplyPalette(ThemePalette np)
        {
            palette = np;
            BackColor = palette.WindowBg;
            ForeColor = palette.Text;
            if (IsHandleCreated) ThemedDialog.ApplyTitleBarTheme(this, palette);
            tabs.SetPalette(palette);
            menuBar.SetPalette(palette);
            findPanel.SetPalette(palette);
            status.SetPalette(palette);
            toast.SetPalette(palette);
            editorHost.BackColor = palette.EditorBg;
            toast.BackColor = palette.EditorBg;
            ReapplyEditorAppearance();
            RelayoutFindPanel();
            Invalidate(true);
        }

        // =====================================================================================
        //  Document management
        // =====================================================================================

        private string DisplayTitle(Document d)
        {
            if (string.IsNullOrEmpty(d.FilePath))
                return d.UntitledNumber <= 1 ? "Untitled" : "Untitled " + d.UntitledNumber;
            string name = "";
            try { name = Path.GetFileName(d.FilePath); } catch { }
            return string.IsNullOrEmpty(name) ? d.FilePath : name;
        }

        private string UntitledName(int n) { return n <= 1 ? "Untitled" : "Untitled " + n; }

        private Document CreateDocument(string filePath, string text, TextEncodingKind enc, int eol, LanguageDef lang, bool langManual, int caret, int anchor, int firstVisible, bool clean)
        {
            return CreateDocument(filePath, text, enc, eol, lang, langManual, caret, anchor, firstVisible, clean, settings.Zoom, false, null);
        }

        private Document CreateDocument(string filePath, string text, TextEncodingKind enc, int eol, LanguageDef lang, bool langManual, int caret, int anchor, int firstVisible, bool clean, int zoom, bool isSecondary, Document owner)
        {
            Document doc = new Document();
            doc.FilePath = filePath ?? "";
            doc.Encoding = enc;
            doc.EolMode = eol;
            doc.LanguageManual = langManual;
            doc.Zoom = zoom;
            doc.IsSecondary = isSecondary;
            doc.Owner = owner;
            if (lang == null) lang = Languages.Detect(doc.FilePath, FirstLineOf(text));
            doc.Language = lang;
            if (string.IsNullOrEmpty(doc.FilePath) && !isSecondary) doc.UntitledNumber = ++nextUntitled;

            string normalized = FileCodec.NormalizeEol(text ?? "", eol);
            IntPtr parentHwnd = isSecondary ? splitContainer.Panel2.Handle : editorHost.Handle;
            ScintillaControl ed = new ScintillaControl(parentHwnd);
            doc.Editor = ed;
            ed.SetEolMode(eol);
            ed.SetLexer(lang);
            ed.ApplyAppearance(palette, settings, lang, zoom);
            ed.DragDropEnabled = true;
            ed.SetText(normalized);
            ed.SetEolMode(eol);
            if (clean)
            {
                ed.EmptyUndoBuffer();
                ed.SetSavePoint();
            }
            int len = ed.Length;
            caret = Math.Max(0, Math.Min(len, caret));
            anchor = Math.Max(0, Math.Min(len, anchor));
            if (caret == 0 && anchor == 0) ed.SetSel(0, 0);
            else ed.SetSel(anchor, caret);
            if (firstVisible > 0) ed.FirstVisibleLine = firstVisible;
            if (!isSecondary) docs.Add(doc);
            else secondaryDoc = doc;
            doc.StatsValid = false;
            sessionDirty = true;
            return doc;
        }

        private static string FirstLineOf(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            int i = text.IndexOf('\n');
            int j = text.IndexOf('\r');
            int end = text.Length;
            if (i >= 0) end = Math.Min(end, i);
            if (j >= 0) end = Math.Min(end, j);
            return text.Substring(0, Math.Min(end, 200));
        }

        public Document NewTab()
        {
            int eol = settings.DefaultEol;
            Document doc = CreateDocument("", "", TextEncodingKind.Utf8, eol, Languages.PlainText, false, 0, 0, 0, true);
            Activate(doc);
            FocusEditor();
            return doc;
        }

        private void NewWelcomeTab()
        {
            string welcome =
                "Welcome to Notepad 11\r\n" +
                "======================\r\n\r\n" +
                "A fast, native text editor with tabs, themes and optional code highlighting.\r\n\r\n" +
                "Getting started\r\n" +
                "  - Start typing here, or press Ctrl+N for a new tab and Ctrl+O to open a file.\r\n" +
                "  - Ctrl+S saves the current tab. Save As is Ctrl+Shift+S.\r\n" +
                "  - Ctrl+F opens Find; Ctrl+H opens Find and Replace.\r\n" +
                "  - Ctrl+G jumps to a line. F5 inserts the date and time.\r\n\r\n" +
                "Coding helpers\r\n" +
                "  - Language highlighting is picked automatically from the file extension.\r\n" +
                "  - Change it any time from the Language menu or the status bar.\r\n" +
                "  - Ctrl+/ toggles comments, Ctrl+D duplicates the line, Alt+Up/Down moves lines.\r\n" +
                "  - Ctrl+Plus / Ctrl+Minus / Ctrl+0 (or Ctrl+Mouse wheel) change the zoom.\r\n\r\n" +
                "This tab is a normal document: select all and delete it, or just close it with Ctrl+W.\r\n";
            Document doc = CreateDocument("", welcome, TextEncodingKind.Utf8, ScintillaControl.SC_EOL_CRLF, Languages.PlainText, false, 0, 0, 0, true);
            settings.ShowWelcome = false;
            Activate(doc);
            FocusEditor();
        }

        public void Activate(Document doc)
        {
            if (doc == null || !docs.Contains(doc)) return;
            Document prev = active;
            active = doc;
            if (prev != null && prev != doc && !prev.Editor.IsDisposed)
                NativeMethods.ShowWindow(prev.Editor.Handle, NativeMethods.SW_HIDE);
            if (!doc.Editor.IsDisposed)
            {
                LayoutEditors();
                NativeMethods.ShowWindow(doc.Editor.Handle, NativeMethods.SW_SHOW);
                NativeMethods.SetFocus(doc.Editor.Handle);
            }
            if (!doc.StatsValid) ScheduleStats();
            tabs.ActiveIndex = docs.IndexOf(doc);
            UpdateTabs();
            UpdateWindowTitle();
            UpdateStatusLight();
            if (settings.BracketHighlight && doc.Editor != null && !doc.Editor.IsDisposed) UpdateBraceHighlight(doc);
            RefreshPreviewVisibility();
            if (settings.PreviewPane) RenderPreview();
            if (findPanel.Visible)
            {
                incrementalAnchor = doc.Editor.SelectionStart;
                DisableFindIncrementalRefresh();
            }
        }

        private void DisableFindIncrementalRefresh()
        {
            if (!findPanel.Visible) return;
            if (string.IsNullOrEmpty(findPanel.Query)) { findPanel.ClearCount(); return; }
            lastMatchCount = 0; lastMatchIndex = -1;
            UpdateCountShown();
        }

        /// <summary>Positions tabs / menu bar / find panel / editor host explicitly (status bar stays Dock=Bottom).</summary>
        private void LayoutChrome()
        {
            if (tabs == null || editorHost == null) return;
            Rectangle c = ClientRectangle;
            if (c.Width <= 0 || c.Height <= 0) return;
            int y = 0;
            int tabH = Ui.S(38);
            tabs.SetBounds(0, y, c.Width, tabH); y += tabH;
            int menuH = Ui.S(30);
            menuBar.SetBounds(0, y, c.Width, menuH); y += menuH;
            if (findPanel.Visible)
            {
                int fh = findPanel.PreferredPanelHeight;
                findPanel.SetBounds(0, y, c.Width, fh); y += fh;
            }
            int statusH = (status != null && status.Visible) ? status.Height : 0;
            editorHost.SetBounds(0, y, c.Width, Math.Max(0, c.Height - y - statusH));
        }

        private void LayoutEditors()
        {
            if (editorHost == null || editorHost.IsDisposed) return;
            LayoutChrome();
            Rectangle r = editorHost.ClientRectangle;
            int w = Math.Max(1, r.Width), h = Math.Max(1, r.Height);
            GrowPanes(w, h);
            foreach (Document d in docs)
            {
                if (d.Editor == null || d.Editor.IsDisposed) continue;
                uint flags = NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE;
                if (d == active) flags |= NativeMethods.SWP_SHOWWINDOW;
                NativeMethods.SetWindowPos(d.Editor.Handle, IntPtr.Zero, 0, 0, PrimaryPaneSize().Width, PrimaryPaneSize().Height, flags);
            }
            if (secondaryDoc != null && settings.SplitView && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed)
            {
                Rectangle r2 = splitContainer.Panel2.ClientRectangle;
                NativeMethods.SetWindowPos(secondaryDoc.Editor.Handle, IntPtr.Zero, 0, 0, Math.Max(1, r2.Width), Math.Max(1, r2.Height), NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW);
            }
            if (toast != null && toast.Visible) toast.BringToFront();
        }

        /// <summary>Splitter bounds survive WinForms layout when we size panes ourselves.</summary>
        private void GrowPanes(int hostW, int hostH)
        {
            try
            {
                if (previewSplit.Visible)
                {
                    int min1 = Ui.S(160), min2 = Ui.S(180);
                    if (hostW < min1 + min2 + previewSplit.SplitterWidth) { previewSplit.Panel1MinSize = 0; previewSplit.Panel2MinSize = 0; return; }
                    previewSplit.Panel1MinSize = min1;
                    previewSplit.Panel2MinSize = min2;
                    int dist = settings.PreviewWidth > 0 ? settings.PreviewWidth : (int)(hostW * 0.62);
                    dist = Math.Max(min1, Math.Min(hostW - min2 - previewSplit.SplitterWidth, dist));
                    if (dist != previewSplit.SplitterDistance) previewSplit.SplitterDistance = dist;
                }
                else if (settings.SplitView)
                {
                    int min1 = Ui.S(160), min2 = Ui.S(160);
                    if (hostW < min1 + min2 + splitContainer.SplitterWidth) { splitContainer.Panel1MinSize = 0; splitContainer.Panel2MinSize = 0; return; }
                    splitContainer.Panel1MinSize = min1;
                    splitContainer.Panel2MinSize = min2;
                    int dist = settings.SplitterX > 0 ? settings.SplitterX : hostW / 2;
                    dist = Math.Max(min1, Math.Min(hostW - min2 - splitContainer.SplitterWidth, dist));
                    if (dist != splitContainer.SplitterDistance) splitContainer.SplitterDistance = dist;
                }
            }
            catch { }
        }

        private Size PrimaryPaneSize()
        {
            if (previewSplit.Visible) return previewSplit.Panel1.ClientSize;
            if (settings.SplitView) return splitContainer.Panel1.ClientSize;
            return editorHost.ClientSize;
        }

        public void FocusEditor()
        {
            Document target = FocusedDoc() ?? active;
            if (target != null && target.Editor != null && !target.Editor.IsDisposed) NativeMethods.SetFocus(target.Editor.Handle);
        }

        /// <summary>Document whose editor currently has OS focus (split pane aware); null when neither does.</summary>
        private Document FocusedDoc()
        {
            try
            {
                IntPtr f = NativeMethods.GetFocus();
                if (f == IntPtr.Zero) return null;
                if (secondaryDoc != null && settings.SplitView && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed && secondaryDoc.Editor.Handle == f)
                    return secondaryDoc;
                if (active != null && active.Editor != null && !active.Editor.IsDisposed && active.Editor.Handle == f)
                    return active;
            }
            catch { }
            return null;
        }

        /// <summary>Document that editing commands should act on (focused pane, else the active tab).</summary>
        private Document CommandDoc()
        {
            Document f = FocusedDoc();
            return f ?? active;
        }

        private void AfterMenuClosed()
        {
            if (!closing && Visible) FocusEditor();
        }

        private bool CloseTab(Document doc)
        {
            if (doc == null || !docs.Contains(doc)) return false;
            int idx = docs.IndexOf(doc);
            if (doc.Editor.GetModify())
            {
                Activate(doc);
                int choice = MessageDialog.AskSave(this, palette, DisplayTitle(doc));
                if (choice == 0) return false;
                if (choice == 1)
                {
                    if (!SaveDocument(doc)) return false;
                }
            }
            if (docs.Count == 1)
            {
                // keep one fresh tab open
                doc.Editor.Dispose();
                docs.Clear();
                active = null;
                sessionDirty = true;
                NewTab();
                return true;
            }
            bool wasActive = doc == active;
            docs.RemoveAt(idx);
            doc.Editor.Dispose();
            sessionDirty = true;
            if (wasActive)
            {
                active = null;
                Activate(docs[Math.Min(idx, docs.Count - 1)]);
            }
            else
            {
                tabs.ActiveIndex = docs.IndexOf(active);
                UpdateTabs();
                UpdateWindowTitle();
            }
            return true;
        }

        private bool ConfirmCloseAll()
        {
            // iterate over a copy because Activate etc. shouldn't change the list here
            foreach (Document doc in docs.ToArray())
            {
                if (doc.Editor == null || doc.Editor.IsDisposed) continue;
                if (doc.Editor.GetModify())
                {
                    Activate(doc);
                    int choice = MessageDialog.AskSave(this, palette, DisplayTitle(doc));
                    if (choice == 0) return false;
                    if (choice == 1 && !SaveDocument(doc)) return false;
                }
            }
            return true;
        }

        private void CloseActiveTab()
        {
            if (active != null) CloseTab(active);
            FocusEditor();
        }

        private void NextTab(int delta)
        {
            if (docs.Count < 2) return;
            int idx = docs.IndexOf(active);
            idx = (idx + delta + docs.Count) % docs.Count;
            Activate(docs[idx]);
            FocusEditor();
        }

        private void ActivateIndexOrLast(int idx)
        {
            if (docs.Count == 0) return;
            idx = Math.Max(0, Math.Min(docs.Count - 1, idx));
            Activate(docs[idx]);
            FocusEditor();
        }

        // =====================================================================================
        //  Tab strip / title / status
        // =====================================================================================

        private void UpdateTabs()
        {
            List<TabStrip.TabInfo> infos = new List<TabStrip.TabInfo>();
            foreach (Document d in docs)
            {
                TabStrip.TabInfo t = new TabStrip.TabInfo();
                t.Title = DisplayTitle(d);
                t.Dirty = d.Editor != null && !d.Editor.IsDisposed && d.Editor.GetModify();
                infos.Add(t);
            }
            int activeIdx = active != null ? docs.IndexOf(active) : -1;
            tabs.SetTabs(infos, activeIdx);
        }

        private void UpdateWindowTitle()
        {
            if (active == null) { Text = "Notepad 11"; return; }
            bool dirty = active.Editor.GetModify();
            Text = (dirty ? "*" : "") + DisplayTitle(active) + " - Notepad 11";
        }

        private void ScheduleStats()
        {
            statsTimer.Stop();
            statsTimer.Start();
        }

        private void RecomputeStats()
        {
            Document doc = active;
            if (doc == null || doc.Editor.IsDisposed) return;
            ScintillaControl ed = doc.Editor;
            doc.CharCount = ed.CountCharacters(0, ed.Length);
            if (ed.Length <= 3 * 1024 * 1024)
            {
                string text = ed.GetText();
                long words = 0;
                bool inWord = false;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    if (char.IsLetterOrDigit(c) || c == '_' || c == '\'')
                    {
                        if (!inWord) { words++; inWord = true; }
                    }
                    else inWord = false;
                }
                doc.WordCount = words;
            }
            else
            {
                doc.WordCount = -1;
            }
            doc.StatsValid = true;
            UpdateStatusLight();
        }

        private void UpdateStatusLight()
        {
            if (status == null) return;
            List<StatusBarControl.Item> left = new List<StatusBarControl.Item>();
            List<StatusBarControl.Item> right = new List<StatusBarControl.Item>();
            Document d = FocusedDoc() ?? active;
            if (d != null && d.Editor != null && !d.Editor.IsDisposed)
            {
                ScintillaControl ed = d.Editor;
                int pos = ed.CurrentPos;
                int line = ed.LineFromPosition(pos) + 1;
                int col = ed.GetColumn(pos) + 1;
                left.Add(new StatusBarControl.Item("Ln " + line + ", Col " + col, "Line and column", null));
                int chars = d.StatsValid ? d.CharCount : ed.CountCharacters(0, ed.Length);
                left.Add(new StatusBarControl.Item(chars + (chars == 1 ? " character" : " characters"), "Number of characters", null));
                if (d.StatsValid)
                    left.Add(new StatusBarControl.Item(d.WordCount < 0 ? "— words" : (d.WordCount + (d.WordCount == 1 ? " word" : " words")), "Number of words", null));
                if (ed.HasSelection)
                {
                    int sel = ed.CountCharacters(Math.Min(ed.SelectionStart, ed.SelectionEnd), Math.Max(ed.SelectionStart, ed.SelectionEnd));
                    left.Add(new StatusBarControl.Item("Selected " + sel + (sel == 1 ? " char" : " chars"), "Selected characters", null));
                }
                if (settings.SplitView && secondaryDoc != null && d == secondaryDoc)
                    left.Add(new StatusBarControl.Item("Split pane", "The right pane — File menu manages it", null));

                right.Add(new StatusBarControl.Item(d.Language.Name, "Click to change the language mode", ShowLanguagePopup));
                right.Add(new StatusBarControl.Item(ZoomPercentText(), "Click to change zoom (Ctrl+Plus / Ctrl+Minus / Ctrl+0)", ShowZoomPopup));
                right.Add(new StatusBarControl.Item(FileCodec.EolName(d.EolMode), "Click to change line endings", ShowEolPopup));
                right.Add(new StatusBarControl.Item(FileCodec.EncodingName(d.Encoding), "Click to change the encoding used when saving", ShowEncodingPopup));
                right.Add(new StatusBarControl.Item("AutoSave: " + (settings.AutoSave ? "On" : "Off"), "Auto-save named files after edits (File menu / Settings)", ToggleAutoSaveFromStatus));
            }
            status.SetItems(left, right);
        }

        private void ToggleAutoSaveFromStatus()
        {
            settings.AutoSave = !settings.AutoSave;
            settings.Save();
            if (settings.AutoSave) ScheduleAutoSave();
            UpdateStatusLight();
            ShowToast("Auto-save " + (settings.AutoSave ? "on — named files save automatically" : "off"));
        }

        private string ZoomPercentText()
        {
            int z = FocusedDoc() != null ? FocusedDoc().Zoom : (active != null ? active.Zoom : settings.Zoom);
            int size = settings.FontSize + z;
            int pct = (int)Math.Round((double)size / settings.FontSize * 100.0);
            return pct + "%";
        }

        public void ShowToast(string message)
        {
            if (toast == null || editorHost == null) return;
            toast.ShowMessage(message, editorHost.ClientRectangle, palette);
        }

        // =====================================================================================
        //  Scintilla notifications
        // =====================================================================================

        private Document FindDocByHandle(IntPtr hwnd)
        {
            if (secondaryDoc != null && secondaryDoc.Editor != null && !secondaryDoc.Editor.IsDisposed && secondaryDoc.Editor.Handle == hwnd)
                return secondaryDoc;
            for (int i = 0; i < docs.Count; i++)
            {
                Document d = docs[i];
                if (d.Editor != null && !d.Editor.IsDisposed && d.Editor.Handle == hwnd) return d;
            }
            return null;
        }

        public bool IsEditorHandle(IntPtr hwnd)
        {
            return FindDocByHandle(hwnd) != null;
        }

        private bool HandleNotify(ref Message m)
        {
            if (m.Msg != NativeMethods.WM_NOTIFY || m.LParam == IntPtr.Zero) return false;
            SCNotification sc = (SCNotification)Marshal.PtrToStructure(m.LParam, typeof(SCNotification));
            Document doc = FindDocByHandle(sc.nmhdr.hwndFrom);
            if (doc == null) return false;

            switch (sc.nmhdr.code)
            {
                case ScintillaControl.SCN_SAVEPOINTLEFT:
                case ScintillaControl.SCN_SAVEPOINTREACHED:
                    sessionDirty = true;
                    if (docs.Count <= 60) UpdateTabs(); else tabs.RefreshTabs();
                    if (doc == active) UpdateWindowTitle();
                    break;

                case ScintillaControl.SCN_UPDATEUI:
                    if (doc == active || doc == FocusedDoc()) UpdateStatusLight();
                    if (settings.BracketHighlight && (doc == active || doc == FocusedDoc())) UpdateBraceHighlight(doc);
                    break;

                case ScintillaControl.SCN_FOCUSIN:
                    // clicking into the secondary pane makes it the command target; status/toolbar follow it
                    if (doc != null && doc != active) { UpdateStatusLight(); }
                    break;

                case ScintillaControl.SCN_MODIFIED:
                    if ((sc.modificationType & (ScintillaControl.SC_MOD_INSERTTEXT | ScintillaControl.SC_MOD_DELETETEXT)) != 0)
                    {
                        sessionDirty = true;
                        if (doc == active || doc == FocusedDoc())
                        {
                            UpdateStatusLight();
                            doc.StatsValid = false;
                            ScheduleStats();
                            doc.Editor.RefreshLineNumberWidthIfNeeded(settings.LineNumbers);
                        }
                        ScheduleAutoSave();
                        if (settings.PreviewPane && !doc.IsSecondary && doc.Language != null && doc.Language.Id == "markdown") RenderPreview();
                    }
                    break;

                case ScintillaControl.SCN_CHARADDED:
                    HandleCharAdded(doc, sc.ch);
                    break;

                case ScintillaControl.SCN_MARGINCLICK:
                    if (sc.margin == 1 && doc.Language != null && doc.Language.CanFold && !doc.Editor.IsDisposed)
                    {
                        int line = (int)Math.Max(0, Math.Min(int.MaxValue, sc.line.ToInt64()));
                        doc.Editor.ToggleFold(line);
                    }
                    break;

                case ScintillaControl.SCN_ZOOM:
                    if (doc == active) UpdateStatusLight();
                    break;
            }
            return false;
        }

        private void HandleCharAdded(Document doc, int ch)
        {
            if (doc != CommandDoc() || !settings.AutoCloseBrackets || doc.Editor.IsDisposed) return;
            ScintillaControl ed = doc.Editor;
            char c = (char)ch;
            string closer = null;
            if (c == '(') closer = ")";
            else if (c == '[') closer = "]";
            else if (c == '{') closer = "}";
            else if (c == '"' || c == '\'')
            {
                if (doc.Language == Languages.PlainText) return;
                int pos = ed.CurrentPos;
                if (pos >= 2)
                {
                    char prev = (char)(ed.GetCharAt(pos - 2) & 0xFF);
                    if (char.IsLetterOrDigit(prev) || prev == '_' || prev == c) return;
                }
                if (pos < ed.Length)
                {
                    char next = (char)(ed.GetCharAt(pos) & 0xFF);
                    if (char.IsLetterOrDigit(next) || next == c || next == ' ' || next == '\t' || next == '\r' || next == '\n') return;
                }
                closer = c.ToString();
            }
            else return;

            if (ed.SelectionStart != ed.SelectionEnd) return;
            ed.BeginUndoAction();
            ed.ReplaceSel(closer);
            int p = ed.CurrentPos;
            ed.SetSel(p - 1, p - 1);
            ed.EndUndoAction();
        }

        /// <summary>Type-over for closing brackets and quotes (returns true when the key was consumed).</summary>
        public bool HandleEditorChar(char ch)
        {
            if (!settings.AutoCloseBrackets) return false;
            Document doc = CommandDoc();
            if (doc == null || doc.Editor.IsDisposed) return false;
            if (ch != ')' && ch != ']' && ch != '}' && ch != '"' && ch != '\'') return false;
            if (ch == '"' || ch == '\'')
            {
                if (doc.Language == Languages.PlainText) return false;
            }
            ScintillaControl ed = doc.Editor;
            if (ed.SelectionStart != ed.SelectionEnd) return false;
            int pos = ed.CurrentPos;
            if (pos >= ed.Length) return false;
            if ((char)(ed.GetCharAt(pos) & 0xFF) != ch) return false;
            // only skip over when the char before the caret is the matching opener
            char expectedOpen = ch == ')' ? '(' : ch == ']' ? '[' : ch == '}' ? '{' : ch;
            if (pos == 0 || (char)(ed.GetCharAt(pos - 1) & 0xFF) != expectedOpen) return false;
            ed.SetSel(pos + 1, pos + 1);
            return true;
        }

        // =====================================================================================
        //  File operations
        // =====================================================================================

        public void OpenFileDialog()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "Open";
                dlg.Filter = Languages.FileDialogFilter();
                dlg.Multiselect = true;
                dlg.CheckFileExists = true;
                dlg.RestoreDirectory = true;
                if (active != null && !string.IsNullOrEmpty(active.FilePath))
                {
                    try { dlg.InitialDirectory = Path.GetDirectoryName(active.FilePath); } catch { }
                }
                if (dlg.ShowDialog(this) != DialogResult.OK) { FocusEditor(); return; }
                Cursor = Cursors.WaitCursor;
                try
                {
                    foreach (string f in dlg.FileNames) OpenFile(f);
                }
                finally { Cursor = Cursors.Default; }
            }
            FocusEditor();
        }

        public Document OpenFile(string path)
        {
            string full;
            try { full = Path.GetFullPath(path); } catch { full = path; }

            // already open?
            foreach (Document d in docs)
            {
                if (!string.IsNullOrEmpty(d.FilePath) && string.Equals(d.FilePath, full, StringComparison.OrdinalIgnoreCase))
                {
                    Activate(d);
                    return d;
                }
            }

            if (!File.Exists(full))
            {
                MessageDialog.Info(this, palette, "Open", "The file could not be found:\n\n" + full, 0, "OK");
                return null;
            }

            LoadedFile lf;
            try
            {
                FileInfo fi = new FileInfo(full);
                if (fi.Length > FileCodec.MaxFileBytes)
                {
                    MessageDialog.Info(this, palette, "Open", "\"" + fi.Name + "\" is " + FormatSize(fi.Length) + ", which is larger than the " + FormatSize(FileCodec.MaxFileBytes) + " limit for a single tab.\n\nThe file was not opened.", 0, "OK");
                    return null;
                }
                lf = FileCodec.ReadFile(full);
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, palette, "Open", "Could not open \"" + full + "\".\n\n" + ex.Message, 0, "OK");
                return null;
            }

            if (lf.IsBinary)
            {
                bool go = MessageDialog.Info(this, palette, "Open", "\"" + Path.GetFileName(full) + "\" appears to be a binary file. Opening it as text may show garbled characters and saving could damage the original file.\n\nOpen it anyway?", 1, "Open anyway");
                if (!go) return null;
            }

            // reuse a pristine untitled tab
            Document reuse = null;
            if (active != null && string.IsNullOrEmpty(active.FilePath) && active.Editor.Length == 0 && !active.Editor.GetModify() && docs.Count >= 1)
                reuse = active;

            LanguageDef lang = Languages.Detect(full, FirstLineOf(lf.Text));
            Document doc;
            if (reuse != null)
            {
                docs.Remove(reuse);
                reuse.Editor.Dispose();
                if (active == reuse) active = null;
                doc = CreateDocument(full, lf.Text, lf.Encoding, lf.EolMode, lang, false, 0, 0, 0, true);
            }
            else
            {
                doc = CreateDocument(full, lf.Text, lf.Encoding, lf.EolMode, lang, false, 0, 0, 0, true);
            }
            settings.AddRecent(full);
            RefreshJumpList();
            sessionDirty = true;
            Activate(doc);
            return doc;
        }

        private static string FormatSize(long bytes)
        {
            if (bytes >= 1024 * 1024) return Math.Round(bytes / (1024.0 * 1024.0), 1) + " MB";
            if (bytes >= 1024) return Math.Round(bytes / 1024.0) + " KB";
            return bytes + " bytes";
        }

        public bool SaveDocument(Document doc)
        {
            if (doc == null) return false;
            if (string.IsNullOrEmpty(doc.FilePath)) return SaveDocumentAs(doc);
            return WriteDocument(doc, doc.FilePath, doc.Encoding, doc.EolMode);
        }

        private bool SaveActive() { return active != null && SaveDocument(active); }

        public bool SaveDocumentAs(Document doc)
        {
            if (doc == null) return false;
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "Save As";
                dlg.Filter = Languages.FileDialogFilter();
                dlg.AddExtension = true;
                dlg.DefaultExt = "txt";
                dlg.OverwritePrompt = true;
                dlg.RestoreDirectory = false;
                dlg.ValidateNames = true;
                if (!string.IsNullOrEmpty(doc.FilePath))
                {
                    try
                    {
                        dlg.InitialDirectory = Path.GetDirectoryName(doc.FilePath);
                        dlg.FileName = Path.GetFileName(doc.FilePath);
                    }
                    catch { }
                }
                else
                {
                    dlg.FileName = DisplayTitle(doc) + ".txt";
                }
                if (dlg.ShowDialog(this) != DialogResult.OK) return false;
                string path = dlg.FileName;
                TextEncodingKind enc = doc.Encoding;
                if (!WriteDocument(doc, path, enc, doc.EolMode)) return false;

                // path may have changed the language when it wasn't chosen manually
                if (!doc.LanguageManual)
                {
                    LanguageDef nl = Languages.Detect(path, null);
                    if (nl != doc.Language)
                    {
                        doc.Language = nl;
                        doc.Editor.SetLexer(nl);
                        doc.Editor.ApplyAppearance(palette, settings, nl, doc.Zoom);
                    }
                }
                return true;
            }
        }

        private bool WriteDocument(Document doc, string path, TextEncodingKind enc, int eol)
        {
            if (doc == null || doc.Editor.IsDisposed) return false;
            try
            {
                string text = FileCodec.NormalizeEol(doc.Editor.GetText(), eol);
                if (FileCodec.IsLossy(text, enc))
                {
                    int choice = MessageDialog.AskLossyEncoding(this, palette, Path.GetFileName(path));
                    if (choice == 0) return false;
                    if (choice == 1) enc = TextEncodingKind.Utf8;
                }
                byte[] bytes = FileCodec.Encode(text, enc);
                FileCodec.WriteFileAtomic(path, bytes);
                doc.FilePath = path;
                doc.Encoding = enc;
                doc.EolMode = eol;
                doc.Editor.SetSavePoint();
                settings.AddRecent(path);
                RefreshJumpList();
                sessionDirty = true;
                try { settings.Save(); } catch { }
                UpdateTabs();
                UpdateWindowTitle();
                UpdateStatusLight();
                ShowToast("Saved " + Path.GetFileName(path));
                return true;
            }
            catch (Exception ex)
            {
                MessageDialog.Info(this, palette, "Save", "Could not save \"" + path + "\".\n\n" + ex.Message + "\n\nCheck that the drive or folder is available and that you have permission to write to it.", 0, "OK");
                return false;
            }
        }

        // =====================================================================================
        //  Session persistence
        // =====================================================================================

        private void SaveSessionNow()
        {
            if (docs.Count == 0) return;
            try
            {
                List<SessionTab> list = new List<SessionTab>();
                long total = 0;
                foreach (Document d in docs)
                {
                    if (d.Editor == null || d.Editor.IsDisposed) continue;
                    SessionTab t = new SessionTab();
                    t.FilePath = d.FilePath ?? "";
                    bool modified = d.Editor.GetModify();
                    string text = d.Editor.GetTextLf();
                    // Clean saved files can be reloaded from disk; keep in-memory text only when needed.
                    bool storeText = modified || string.IsNullOrEmpty(t.FilePath) || !File.Exists(t.FilePath);
                    if (storeText)
                    {
                        total += text.Length;
                        if (total > 24 * 1024 * 1024) storeText = false;
                    }
                    t.Text = storeText ? text : "";
                    t.Codepage = (int)d.Encoding;
                    t.EolMode = d.EolMode;
                    int len = d.Editor.Length;
                    t.Caret = Math.Min(len, d.Editor.CurrentPos);
                    t.Anchor = Math.Min(len, d.Editor.Anchor);
                    t.FirstVisibleLine = d.Editor.FirstVisibleLine;
                    t.Zoom = d.Zoom;
                    if (d == active && secondaryDoc != null && !secondaryDoc.Editor.IsDisposed)
                    {
                        t.SecondaryPath = secondaryDoc.FilePath ?? "";
                        t.SecondaryCaret = Math.Min(secondaryDoc.Editor.Length, secondaryDoc.Editor.CurrentPos);
                    }
                    t.LanguageId = d.Language != null ? d.Language.Id : "text";
                    t.LanguageManual = d.LanguageManual;
                    t.Dirty = modified;
                    list.Add(t);
                }
                int activeIdx = active != null ? docs.IndexOf(active) : 0;
                SessionStore.Save(list, Math.Max(0, activeIdx));
            }
            catch { }
        }

        private void RestoreSession()
        {
            if (!File.Exists(AppSettings.SessionPath)) return;
            int activeIdx;
            List<SessionTab> list = SessionStore.Load(out activeIdx);
            if (list == null || list.Count == 0) return;

            Document toActivate = null;
            try
            {
                for (int i = 0; i < list.Count; i++)
                {
                    SessionTab t = list[i];
                    string path = t.FilePath ?? "";
                    string text = t.Text ?? "";
                    bool hasFile = path.Length > 0 && File.Exists(path);
                    TextEncodingKind enc = (TextEncodingKind)Math.Max(0, Math.Min(4, t.Codepage));
                    int eol = Math.Max(0, Math.Min(2, t.EolMode));
                    Document doc;
                    int tabZoom = Math.Max(-10, Math.Min(30, t.Zoom));
                    if (hasFile && text.Length == 0)
                    {
                        // clean saved file: reload from disk
                        LoadedFile lf;
                        try { lf = FileCodec.ReadFile(path); } catch { continue; }
                        if (lf.IsBinary) continue;
                        LanguageDef lang = t.LanguageManual ? Languages.ById(t.LanguageId) : Languages.Detect(path, FirstLineOf(lf.Text));
                        doc = CreateDocument(path, lf.Text, lf.Encoding, lf.EolMode, lang, t.LanguageManual, t.Caret, t.Anchor, 0, true, tabZoom, false, null);
                    }
                    else if (path.Length == 0 && text.Length == 0)
                    {
                        // empty untitled tab (clean)
                        LanguageDef lang = t.LanguageManual ? Languages.ById(t.LanguageId) : Languages.PlainText;
                        doc = CreateDocument("", "", enc, eol, lang, t.LanguageManual, 0, 0, 0, true, tabZoom, false, null);
                    }
                    else
                    {
                        // in-memory buffer: unsaved changes to a saved file, or an untitled tab with text
                        string usePath = hasFile ? path : "";
                        LanguageDef lang;
                        if (t.LanguageManual) lang = Languages.ById(t.LanguageId);
                        else if (hasFile) lang = Languages.Detect(path, FirstLineOf(text));
                        else lang = Languages.PlainText;
                        bool clean = !t.Dirty;
                        // clean=false keeps the freshly loaded text marked as modified (stored text = unsaved changes)
                        doc = CreateDocument(usePath, text, enc, eol, lang, t.LanguageManual, 0, 0, 0, clean, tabZoom, false, null);
                        doc.Editor.EmptyUndoBuffer();
                        if (clean) { /* saved path text with no changes */ }
                        int len = doc.Editor.Length;
                        doc.Editor.SetSel(Math.Max(0, Math.Min(len, t.Anchor)), Math.Max(0, Math.Min(len, t.Caret)));
                    }
                    try { doc.Editor.FirstVisibleLine = Math.Max(0, t.FirstVisibleLine); } catch { }
                    if (i == activeIdx)
                    {
                        toActivate = doc;
                        // v1.2: remember (but don't open yet) this tab's secondary file; opened lazily by split logic
                        pendingSecondary = !string.IsNullOrEmpty(t.SecondaryPath) ? t.SecondaryPath : "";
                        pendingSecondaryCaret = t.SecondaryCaret;
                    }
                }
            }
            catch { }
            if (docs.Count > 0) Activate(toActivate ?? docs[0]);
        }

        // =====================================================================================
        //  Message filter for Scintilla shortcuts
        // =====================================================================================

        private sealed class EditorKeyFilter : IMessageFilter
        {
            private readonly MainForm form;
            public EditorKeyFilter(MainForm f) { form = f; }

            public bool PreFilterMessage(ref Message m)
            {
                if (!form.Visible || form.closing) return false;
                if (m.Msg == 0x0100 || m.Msg == 0x0104) // WM_KEYDOWN / WM_SYSKEYDOWN
                {
                    if (!form.IsEditorHandle(m.HWnd)) return false;
                    if (Form.ActiveForm != form) return false;
                    Keys key = (Keys)((int)m.WParam & 0xFFFF) & Keys.KeyCode;
                    Keys mods = Control.ModifierKeys & (Keys.Control | Keys.Shift | Keys.Alt);
                    return form.HandleEditorKeyDown(key, mods, m.Msg == 0x0104);
                }
                if (m.Msg == 0x0102) // WM_CHAR
                {
                    if (!form.IsEditorHandle(m.HWnd)) return false;
                    if (Form.ActiveForm != form) return false;
                    return form.HandleEditorChar((char)((int)m.WParam & 0xFFFF));
                }
                if (m.Msg == 0x020A) // WM_MOUSEWHEEL
                {
                    if (!form.IsEditorHandle(m.HWnd)) return false;
                    if ((Control.ModifierKeys & Keys.Control) != 0)
                    {
                        short delta = (short)((long)m.WParam >> 16);
                        if (delta != 0) form.ZoomBy(delta > 0 ? 1 : -1);
                        return true;
                    }
                }
                return false;
            }
        }
    }
}

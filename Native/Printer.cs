using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Notepad11
{
    /// <summary>Prints a Scintilla document with GDI via SCI_FORMATRANGE (styles and colours preserved).</summary>
    public static class Printer
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SciRectL
        {
            public int left, top, right, bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SciRangeFull
        {
            public long chrgMin;
            public long chrgMax;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SciTextRangeFull
        {
            public SciRangeFull chrg;
            public IntPtr lpstrText; // unused for SCI_FORMATRANGE
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SciFormatRange
        {
            public IntPtr hdc;
            public IntPtr hdcTarget;
            public SciRectL rc;
            public SciRectL rcPage;
            public SciTextRangeFull chrgFull;
        }

        /// <summary>Prints text with the standard print dialog. Returns true when printing was not cancelled.</summary>
        public static bool PrintDocument(IWin32Window owner, ScintillaControl editor, string title)
        {
            if (editor == null || editor.IsDisposed) return false;

            using (PrintDocument pd = new PrintDocument())
            {
                pd.DocumentName = title ?? "Notepad 11";
                pd.PrintController = new StandardPrintController();

                using (PrintDialog dlg = new PrintDialog())
                {
                    dlg.Document = pd;
                    if (dlg.ShowDialog(owner) != DialogResult.OK) return false;

                    long nextChar = 0; // SCI_FORMATRANGE returns the first not-printed position

                    pd.PrintPage += delegate(object sender, PrintPageEventArgs e)
                    {
                        IntPtr hdc = e.Graphics.GetHdc();
                        try
                        {
                            SciRectL rc = new SciRectL
                            {
                                left = e.MarginBounds.Left,
                                top = e.MarginBounds.Top,
                                right = e.MarginBounds.Right,
                                bottom = e.MarginBounds.Bottom
                            };
                            SciRectL rcPage = new SciRectL
                            {
                                left = e.PageBounds.Left,
                                top = e.PageBounds.Top,
                                right = e.PageBounds.Right,
                                bottom = e.PageBounds.Bottom
                            };
                            SciFormatRange fr = new SciFormatRange();
                            fr.hdc = hdc;
                            fr.hdcTarget = hdc;
                            fr.rc = rc;
                            fr.rcPage = rcPage;
                            fr.chrgFull.chrg.chrgMin = nextChar;
                            fr.chrgFull.chrg.chrgMax = -1; // to end of document
                            IntPtr buf = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(SciFormatRange)));
                            try
                            {
                                Marshal.StructureToPtr(fr, buf, false);
                                int nextPos = (int)editor.Send(ScintillaControl.SCI_FORMATRANGE, new IntPtr(1), buf);
                                if (nextPos < 0) { e.HasMorePages = false; nextChar = editor.Length; }
                                else
                                {
                                    nextChar = nextPos;
                                    e.HasMorePages = nextPos < editor.Length;
                                }
                            }
                            finally { Marshal.FreeHGlobal(buf); }
                        }
                        finally { e.Graphics.ReleaseHdc(hdc); }
                    };

                    try { pd.Print(); return true; }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Printing failed:\n\n" + ex.Message, "Notepad 11", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }
        }
    }
}

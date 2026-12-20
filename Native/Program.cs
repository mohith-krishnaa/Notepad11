using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace Notepad11
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e) { ReportError(e.Exception); };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e) { ReportError(e.ExceptionObject as Exception); };

            try
            {
                Ui.Init();
                ScintillaLoader.Load();
                Application.Run(new MainForm(args));
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }
        }

        private static void ReportError(Exception ex)
        {
            try
            {
                string msg = ex == null ? "Unknown error" : ex.Message;
                MessageBox.Show("Notepad 11 encountered an unexpected error:\n\n" + msg, "Notepad 11", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        /// <summary>Launches a second independent Notepad 11 window/process.</summary>
        public static void StartNewWindow()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Notepad11
{
    internal static class Program
    {
        /// <summary>Internal switch used by File → New window to bypass single-instance forwarding.</summary>
        public const string NewInstanceFlag = "--notepad11-new-instance";
        public const string PipeName = "Notepad11.OpenFiles.v1";
        private const string MutexName = @"Local\Notepad11.SingleInstance";

        private static Mutex instanceMutex;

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
                AppJumpList.SetProcessAppID();

                bool forceNew = false;
                List<string> files = new List<string>();
                if (args != null)
                {
                    foreach (string a in args)
                    {
                        if (a == NewInstanceFlag) { forceNew = true; continue; }
                        if (!string.IsNullOrEmpty(a)) files.Add(a);
                    }
                }

                bool listenForFiles = forceNew == false;
                if (!forceNew && !TryBecomePrimary())
                {
                    // A primary instance is already running: hand it the files and exit.
                    if (TryForwardFiles(files)) return;
                    // It may have exited in between; try once more to become primary.
                    if (!TryBecomePrimary()) { TryForwardFiles(files); return; }
                    listenForFiles = true;
                }

                Ui.Init();
                ScintillaLoader.Load();
                Application.Run(new MainForm(files.ToArray(), listenForFiles));
            }
            catch (Exception ex)
            {
                ReportError(ex);
            }
        }

        /// <summary>Acquires the single-instance mutex. Returns true if this process is (now) the primary.</summary>
        private static bool TryBecomePrimary()
        {
            try
            {
                bool createdNew;
                if (instanceMutex == null)
                    instanceMutex = new Mutex(true, MutexName, out createdNew);
                else
                {
                    try { createdNew = instanceMutex.WaitOne(0, false); }
                    catch (AbandonedMutexException) { createdNew = true; }
                    catch { createdNew = false; }
                    if (createdNew) return true;
                    return false;
                }
                if (createdNew) return true;
                // Another process holds it: don't block; caller will try forwarding.
                return false;
            }
            catch { return true; } // mutex unavailable (very old OS): just run normally
        }

        /// <summary>Sends file paths to the running primary instance over a named pipe. Returns true on success.</summary>
        private static bool TryForwardFiles(List<string> files)
        {
            try
            {
                using (NamedPipeClientStream client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out))
                {
                    client.Connect(3000);
                    using (StreamWriter w = new StreamWriter(client, new UTF8Encoding(false)))
                    {
                        foreach (string f in files) w.WriteLine(f);
                        w.WriteLine("");
                        w.Flush();
                    }
                }
                return true;
            }
            catch { return false; }
        }

        private static void ReportError(Exception ex)
        {
            try
            {
                string msg = ex == null ? "Unknown error" : ex.Message;
                try
                {
                    string log = Path.Combine(AppSettings.AppDataDir, "crash.log");
                    Directory.CreateDirectory(AppSettings.AppDataDir);
                    File.AppendAllText(log, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine);
                }
                catch { }
                MessageBox.Show("Notepad 11 encountered an unexpected error:\n\n" + msg, "Notepad 11", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }

        /// <summary>Launches a second independent Notepad 11 window/process (bypasses single-instance).</summary>
        public static void StartNewWindow()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = Application.ExecutablePath;
                psi.Arguments = NewInstanceFlag;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch { }
        }
    }
}

using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FreeCrosshair
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args.Length > 0 && string.Equals(args[0], "--self-test", StringComparison.OrdinalIgnoreCase))
            {
                string reportPath = args.Length > 1 ? args[1] : Path.Combine(SettingsStore.GetDataDirectory(), "self-test.txt");
                return SelfTest.Run(reportPath);
            }

            bool createdNew;
            using (Mutex instanceMutex = new Mutex(true, @"Local\FreeCrosshair.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // Tell the already-running instance to bring its settings window back.
                    uint message = NativeMethods.RegisterWindowMessage("FreeCrosshair.ShowSettingsMessage");
                    if (message != 0)
                        NativeMethods.PostMessage(NativeMethods.HWND_BROADCAST, message, IntPtr.Zero, IntPtr.Zero);
                    return 0;
                }

                try { NativeMethods.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    LogError(e.Exception);
                    MessageBox.Show("程序遇到一个未预期的问题，但仍在运行。\r\n\r\n" + e.Exception.Message + "\r\n\r\n如界面异常，请退出并重新启动程序。",
                        "自由准星", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Exception ex = e.ExceptionObject as Exception;
                    LogError(ex);
                };

                try
                {
                    Application.Run(new SettingsForm());
                }
                catch (Exception ex)
                {
                    LogError(ex);
                    MessageBox.Show("自由准星启动失败：\r\n\r\n" + ex.Message, "自由准星", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }

                GC.KeepAlive(instanceMutex);
            }
            return 0;
        }

        private static void LogError(Exception ex)
        {
            try
            {
                if (ex == null) return;
                string dir = SettingsStore.GetDataDirectory();
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, "error.log");
                string text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n";
                File.AppendAllText(file, text, new UTF8Encoding(false));
            }
            catch
            {
            }
        }
    }
}

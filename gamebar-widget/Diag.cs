using System;
using System.IO;
using Windows.Storage;

namespace FreeCrosshair.GameBar
{
    /// <summary>Small, local-only diagnostics trail for activation and startup troubleshooting.</summary>
    internal static class Diag
    {
        private static readonly object Gate = new object();

        public static void Write(string message)
        {
            try
            {
                string folder = ApplicationData.Current.LocalFolder.Path;
                string file = Path.Combine(folder, "startup.log");
                lock (Gate)
                {
                    File.AppendAllText(file, DateTime.Now.ToString("HH:mm:ss.fff") + " " + message + "\r\n");
                }
            }
            catch
            {
            }
        }
    }
}

using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace PersianProofreader.AddIn
{
    /// <summary>
    /// Local diagnostics for VSTO activation.
    /// Logs exception types, HRESULTs and stack locations only; never exception messages,
    /// document text, selections, or other user content.
    /// </summary>
    internal static class AddInDiagnostics
    {
        private static readonly object Gate = new object();

        internal static string LogPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PersianProofreader", "logs",
                    "addin-" + DateTime.Now.ToString("yyyy-MM-dd") + ".log");
            }
        }

        internal static void Write(string stage, Exception exception = null)
        {
            try
            {
                string directory = Path.GetDirectoryName(LogPath);
                if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);

                var message = new StringBuilder();
                message.Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"));
                message.Append(" [").Append(stage).Append("]");

                // Exception messages can accidentally include user-provided text.
                // Keep only structural diagnostics needed to identify the failing code path.
                Exception current = exception;
                int depth = 0;
                while (current != null && depth < 8)
                {
                    message.AppendLine();
                    message.Append("Exception[").Append(depth).Append("]: ");
                    message.Append(current.GetType().FullName);
                    message.Append(" HRESULT=0x").Append(current.HResult.ToString("X8"));
                    if (!string.IsNullOrEmpty(current.StackTrace))
                    {
                        message.AppendLine();
                        message.Append(current.StackTrace);
                    }
                    current = current.InnerException;
                    depth++;
                }

                message.AppendLine();
                lock (Gate) File.AppendAllText(LogPath, message.ToString(), new UTF8Encoding(false));
            }
            catch
            {
                // Diagnostics must never prevent Word or the add-in from starting.
            }
        }

        internal static void ShowInitializationFailure(Exception exception)
        {
            Write("INITIALIZATION_FAILED", exception);
            try
            {
                MessageBox.Show(
                    "افزونه در Word بارگذاری شده، اما پنل ویراستار راه‌اندازی نشد.\r\n" +
                    "گزارش خطا در مسیر زیر ذخیره شده است:\r\n" + LogPath,
                    "ویراستار فارسی",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning,
                    MessageBoxDefaultButton.Button1,
                    MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);
            }
            catch { }
        }
    }
}

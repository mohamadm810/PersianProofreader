using System;
using System.Linq;
using System.Windows.Forms;

namespace NEVISA.Manager
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--verify-payload", StringComparison.OrdinalIgnoreCase)))
                return Payload.VerifyEmbeddedPayload();

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
            return 0;
        }
    }
}

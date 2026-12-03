using System;
using System.Threading;
using System.Windows.Forms;

namespace EyeGuardian
{
    static class Program
    {
        [STAThread]
        static int Main()
        {
            using (var mutex = new Mutex(true, @"Local\EyeGuardian.SingleInstance", out bool first))
            {
                if (!first)
                {
                    MessageBox.Show("EyeGuardian is already running (see the system tray).", "EyeGuardian",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }
#if NET
                Application.SetHighDpiMode(HighDpiMode.SystemAware);
#endif
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(ConfigStore.Load()));
                return 0;
            }
        }
    }
}

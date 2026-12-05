using System;
using System.Windows.Forms;

namespace BoxingTimer
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            StorageManager.Load();
            Application.Run(new MainForm());
        }
    }
}
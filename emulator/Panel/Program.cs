using System;
using System.Threading;
using System.Windows.Forms;

namespace GlockControl
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            bool first;
            using (var mutex = new Mutex(true, "Local\\GLOCK.DarkOrbit10.Control", out first))
            {
                if (!first) { MessageBox.Show("GLOCK paneli zaten açık. Sistem tepsisindeki simgeyi kullanın."); return; }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new ControlForm());
            }
        }
    }
}

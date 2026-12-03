using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        // 只允许一个实例运行，重复启动会直接退出
        bool created;
        using (Mutex mutex = new Mutex(true, "WorldClockWidget_SingleInstance_7A1D", out created))
        {
            if (!created) return;

            try { SetProcessDPIAware(); } catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ClockForm());
        }
    }
}

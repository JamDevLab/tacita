using System.Threading;
using System.Windows.Forms;
using Tacita.App;

internal static class Program
{
    private const string MutexName = @"Local\Tacita.SingleInstance.v1";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, MutexName, out var isFirstInstance);

        if (!isFirstInstance)
        {
            // A second start toggles the running instance instead of doing nothing.
            SingleInstanceIpc.Send("toggle");
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Core Audio needs an initialized COM apartment; the tray is created before the
        // message loop, which would normally do this.
        Application.OleRequired();

        var log = new FileLog();
        Application.ThreadException += (_, e) => log.Error("Unhandled UI exception.", e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => log.Error("Unhandled exception.", e.ExceptionObject as Exception);

        try
        {
            using var context = new TrayContext(log);
            Application.Run(context);
        }
        catch (Exception ex)
        {
            log.Error("Tacita failed to start.", ex);
            MessageBox.Show(
                $"Tacita failed to start:\n\n{ex.Message}",
                "Tacita",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}

using System.Threading;
using System.Windows.Forms;
using Tacita.App;
using Tacita.Core;

internal static class Program
{
    private const string MutexName = @"Local\Tacita.SingleInstance.v1";

    // Exit codes for scripts: 0 ok (for --status: microphone open), 1 muted (--status only),
    // 2 Tacita is not running, 3 state unknown (--status only), 64 unknown argument.
    private const int ExitNotRunning = 2;
    private const int ExitUsage = 64;

    [STAThread]
    private static int Main(string[] args)
    {
        // "--restart" is passed by Tacita itself when it restarts to apply settings.
        var restart = args.Contains("--restart", StringComparer.OrdinalIgnoreCase);
        RemoteAction? command = null;
        foreach (var arg in args.Where(a => !a.Equals("--restart", StringComparison.OrdinalIgnoreCase)))
        {
            if (command is null && RemoteApi.TryParseAction(arg, out var parsed))
            {
                command = parsed;
            }
            else
            {
                return ExitUsage;
            }
        }

        using var mutex = new Mutex(initiallyOwned: false, MutexName);
        if (!TryOwn(mutex, restart ? 5000 : 0))
        {
            if (restart)
            {
                return ExitNotRunning;
            }

            // A second start hands its command (default: toggle) to the running instance and ends here.
            var reply = SingleInstanceIpc.Send(command ?? RemoteAction.Toggle);
            return reply switch
            {
                null => ExitNotRunning,
                "muted" => command == RemoteAction.Status ? 1 : 0,
                "unknown" => command == RemoteAction.Status ? 3 : 0,
                _ => 0,
            };
        }

        if (command is not null)
        {
            // A command is meant for a running instance; starting the tray for it would surprise scripts.
            return ExitNotRunning;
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
                Loc.F("Tacita failed to start:\n\n{0}", ex.Message),
                "Tacita",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }

        return 0;
    }

    /// <summary>
    /// Takes the single-instance mutex. A restarting copy waits for the old process to exit; a
    /// mutex left by a process that ended is "abandoned", which still hands over ownership.
    /// </summary>
    private static bool TryOwn(Mutex mutex, int waitMs)
    {
        try
        {
            return mutex.WaitOne(waitMs);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }
}

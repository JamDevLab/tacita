using Tacita.Core;

namespace Tacita.App;

/// <summary>Appends to %APPDATA%\Tacita\tacita.log and rotates at 512 KB. Never throws.</summary>
internal sealed class FileLog : ITacitaLog
{
    private const long MaxBytes = 512 * 1024;
    private readonly object _gate = new();

    public FileLog()
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tacita");
        Directory.CreateDirectory(directory);
        FilePath = Path.Combine(directory, "tacita.log");
    }

    public string FilePath { get; }

    public void Info(string message) => Write("INFO", message, null);

    public void Warn(string message) => Write("WARN", message, null);

    public void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    private void Write(string level, string message, Exception? exception)
    {
        lock (_gate)
        {
            try
            {
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > MaxBytes)
                {
                    File.Move(FilePath, FilePath + ".1", overwrite: true);
                }

                var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}";
                if (exception is not null)
                {
                    line += Environment.NewLine + exception;
                }

                File.AppendAllText(FilePath, line + Environment.NewLine);
            }
            catch
            {
                // Logging must never take the app down.
            }
        }
    }
}

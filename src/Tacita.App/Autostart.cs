using Microsoft.Win32;

namespace Tacita.App;

/// <summary>Autostart lives in HKCU\...\Run, so no admin rights and no shortcut file are needed.</summary>
internal static class Autostart
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Tacita";

    private static string Executable => Environment.ProcessPath ?? Application.ExecutablePath;

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        // An entry for another path (portable file moved) does not start this program.
        return key?.GetValue(ValueName) is string value
            && string.Equals(value.Trim('"'), Executable, StringComparison.OrdinalIgnoreCase);
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("The autostart registry key could not be opened.");

        if (enabled)
        {
            key.SetValue(ValueName, $"\"{Executable}\"");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}

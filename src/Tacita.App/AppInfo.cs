using System.Reflection;

namespace Tacita.App;

/// <summary>Name, version and project link shown in the settings footer.</summary>
internal static class AppInfo
{
    public const string Name = "Tacita";
    public const string RepoUrl = "https://github.com/JamDevLab/tacita";
    public const string LicenseName = "Apache-2.0";

    public static string Version
    {
        get
        {
            var info = Assembly.GetExecutingAssembly()
                .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
            // The SDK appends "+<commit>" to the informational version; users do not need it.
            return string.IsNullOrWhiteSpace(info) ? "unknown" : info.Split('+')[0];
        }
    }
}

using System.Reflection;

namespace Tacita.App;

/// <summary>Name, version and project links shown in the About dialog.</summary>
internal static class AppInfo
{
    public const string Name = "Tacita";
    public const string RepoUrl = "https://github.com/JamDevLab/tacita";
    public const string LicenseName = "Apache-2.0";
    public const string LicenseUrl = RepoUrl + "/blob/main/LICENSE";
    public const string IssuesUrl = RepoUrl + "/issues";
    public const string ThirdPartyUrl = RepoUrl + "/blob/main/THIRD-PARTY-NOTICES.md";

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

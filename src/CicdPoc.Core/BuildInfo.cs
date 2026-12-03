using System.Reflection;

namespace CicdPoc.Core;

/// <summary>
/// Identifies exactly which build is running and where. The pipeline stamps the
/// version and commit at build time, so the same value can be checked in DEV, QA,
/// STAGING and PROD to prove "build once, deploy many".
/// </summary>
public sealed record BuildInfo(string Version, string Commit, string Environment)
{
    public const string LocalVersion = "0.0.0-local";
    public const string LocalCommit = "local";

    /// <summary>
    /// Reads the informational version (<c>1.0.42+abc1234</c>) from an assembly.
    /// Everything after the first '+' is treated as the commit.
    /// </summary>
    public static BuildInfo FromAssembly(Assembly assembly, string environment)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        return Parse(informational, environment);
    }

    /// <summary>Splits <c>version+commit</c> into its parts, with sensible local defaults.</summary>
    public static BuildInfo Parse(string? informationalVersion, string environment)
    {
        if (string.IsNullOrWhiteSpace(informationalVersion))
        {
            return new BuildInfo(LocalVersion, LocalCommit, environment);
        }

        var plus = informationalVersion.IndexOf('+');
        if (plus < 0)
        {
            return new BuildInfo(informationalVersion, LocalCommit, environment);
        }

        var version = informationalVersion[..plus];
        var commit = informationalVersion[(plus + 1)..];
        return new BuildInfo(
            string.IsNullOrEmpty(version) ? LocalVersion : version,
            string.IsNullOrEmpty(commit) ? LocalCommit : commit,
            environment);
    }
}

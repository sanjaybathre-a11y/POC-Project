using System.Text.RegularExpressions;

namespace CicdPoc.Core;

/// <summary>
/// Says whether the secrets arrived, without ever revealing them. The CD stages call
/// <c>/api/config/status</c> to prove that Key Vault values replaced the template placeholders.
/// </summary>
public sealed record ConfigStatus(bool PostgresConfigured, bool OktaConfigured)
{
    // Template placeholders look like __POSTGRES_PASSWORD__.
    private static readonly Regex PlaceholderPattern = new("__[A-Za-z0-9_]+__", RegexOptions.Compiled);

    /// <summary>True when a value is present and is not an unreplaced template placeholder.</summary>
    public static bool IsConfigured(string? value) =>
        !string.IsNullOrWhiteSpace(value) && !PlaceholderPattern.IsMatch(value);

    public static ConfigStatus From(string? postgresConnectionString, OktaSettings okta)
    {
        ArgumentNullException.ThrowIfNull(okta);

        return new ConfigStatus(
            PostgresConfigured: IsConfigured(postgresConnectionString),
            OktaConfigured: IsConfigured(okta.Domain)
                            && IsConfigured(okta.ClientId)
                            && IsConfigured(okta.ClientSecret));
    }
}

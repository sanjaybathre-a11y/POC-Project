namespace CicdPoc.Core;

/// <summary>
/// Okta OpenID Connect client settings, bound from the "Okta" configuration section.
/// The checked-in appsettings.json holds only placeholders; real values are injected
/// at deploy time from Azure Key Vault (see docs/CONFIGURATION.md).
/// </summary>
public sealed class OktaSettings
{
    public const string SectionName = "Okta";

    /// <summary>Okta org URL, for example https://your-org.okta.com</summary>
    public string Domain { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    /// <summary>A secret. Never log it, return it from an API, or show it in a page.</summary>
    public string ClientSecret { get; set; } = string.Empty;
}

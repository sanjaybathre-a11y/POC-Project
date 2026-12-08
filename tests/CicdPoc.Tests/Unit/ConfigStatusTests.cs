using CicdPoc.Core;

namespace CicdPoc.Tests.Unit;

[Trait("Category", "Unit")]
public class ConfigStatusTests
{
    private static OktaSettings RealOkta() => new()
    {
        Domain = "https://example.okta.com",
        ClientId = "client-id",
        ClientSecret = "client-secret",
    };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("__OKTA_CLIENT_SECRET__")]
    [InlineData("Host=__POSTGRES_HOST__;Port=5432;Password=__POSTGRES_PASSWORD__")]
    public void IsConfigured_IsFalse_ForMissingOrPlaceholderValues(string? value)
    {
        Assert.False(ConfigStatus.IsConfigured(value));
    }

    [Theory]
    [InlineData("Host=db;Port=5432;Database=app;Username=u;Password=p")]
    [InlineData("https://example.okta.com")]
    [InlineData("abc123")]
    public void IsConfigured_IsTrue_ForRealValues(string value)
    {
        Assert.True(ConfigStatus.IsConfigured(value));
    }

    [Fact]
    public void From_ReportsEverythingConfigured_WhenAllValuesAreReal()
    {
        var status = ConfigStatus.From("Host=db;Database=app;Username=u;Password=p", RealOkta());

        Assert.True(status.PostgresConfigured);
        Assert.True(status.OktaConfigured);
    }

    [Fact]
    public void From_ReportsNothingConfigured_WhenTemplatePlaceholdersRemain()
    {
        var okta = new OktaSettings
        {
            Domain = "__OKTA_DOMAIN__",
            ClientId = "__OKTA_CLIENT_ID__",
            ClientSecret = "__OKTA_CLIENT_SECRET__",
        };

        var status = ConfigStatus.From("Host=__POSTGRES_HOST__;Password=__POSTGRES_PASSWORD__", okta);

        Assert.False(status.PostgresConfigured);
        Assert.False(status.OktaConfigured);
    }

    [Fact]
    public void From_OktaIsNotConfigured_WhenOnlyTheSecretIsMissing()
    {
        var okta = RealOkta();
        okta.ClientSecret = "__OKTA_CLIENT_SECRET__";

        var status = ConfigStatus.From("Host=db;Database=app;Username=u;Password=p", okta);

        Assert.True(status.PostgresConfigured);
        Assert.False(status.OktaConfigured);
    }

    [Fact]
    public void From_RejectsNullSettings()
    {
        Assert.Throws<ArgumentNullException>(() => ConfigStatus.From("x", null!));
    }
}

using System.Text.Json;
using CicdPoc.Core;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CicdPoc.Tests.Integration;

/// <summary>
/// Proves that deploy-time values replace the template placeholders, and that the status
/// endpoint reports it without ever returning a secret.
/// </summary>
[Trait("Category", "Integration")]
public class ConfigStatusEndpointTests : IClassFixture<WebApplicationFactory<Program>>
{
    private const string SecretValue = "super-secret-value-that-must-never-leak";

    private readonly WebApplicationFactory<Program> _factory;

    public ConfigStatusEndpointTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    private HttpClient ClientWith(Dictionary<string, string?> settings) =>
        _factory
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(settings)))
            .CreateClient();

    [Fact]
    public async Task ConfigStatus_WithInjectedValues_ReportsConfigured_AndNeverReturnsTheSecret()
    {
        var client = ClientWith(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Postgres"] = $"Host=db;Port=5432;Database=app;Username=u;Password={SecretValue}",
            ["Okta:Domain"] = "https://example.okta.com",
            ["Okta:ClientId"] = "client-id",
            ["Okta:ClientSecret"] = SecretValue,
        });

        var body = await client.GetStringAsync("/api/config/status");
        var status = JsonSerializer.Deserialize<ConfigStatus>(body, JsonSerializerOptions.Web);

        Assert.NotNull(status);
        Assert.True(status.PostgresConfigured);
        Assert.True(status.OktaConfigured);
        Assert.DoesNotContain(SecretValue, body);
    }

    [Fact]
    public async Task ConfigStatus_WithTemplatePlaceholders_ReportsNotConfigured()
    {
        var client = ClientWith(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Postgres"] = "Host=__POSTGRES_HOST__;Password=__POSTGRES_PASSWORD__",
            ["Okta:Domain"] = "__OKTA_DOMAIN__",
            ["Okta:ClientId"] = "__OKTA_CLIENT_ID__",
            ["Okta:ClientSecret"] = "__OKTA_CLIENT_SECRET__",
        });

        var body = await client.GetStringAsync("/api/config/status");
        var status = JsonSerializer.Deserialize<ConfigStatus>(body, JsonSerializerOptions.Web);

        Assert.NotNull(status);
        Assert.False(status.PostgresConfigured);
        Assert.False(status.OktaConfigured);
    }
}

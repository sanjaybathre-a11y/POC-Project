using CicdPoc.Core;
using CicdPoc.Web.Api;
using CicdPoc.Web.Components;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddHealthChecks();
builder.Services.AddSingleton<TaskService>();

// Settings come from the appsettings.json template. Real values are injected at deploy time
// (environment variables sourced from Azure Key Vault), which override the placeholders.
builder.Services.Configure<OktaSettings>(builder.Configuration.GetSection(OktaSettings.SectionName));

// DEPLOY_ENVIRONMENT (DEV / QA / STAGING / PROD) is set by the CD stage at run time.
// The binary and container image are identical in every environment.
var deployEnvironment = builder.Configuration["DEPLOY_ENVIRONMENT"] ?? builder.Environment.EnvironmentName;
builder.Services.AddSingleton(_ => BuildInfo.FromAssembly(typeof(Program).Assembly, deployEnvironment));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// TLS is terminated by the hosting platform, so there is no HTTPS redirection here.
app.UseAntiforgery();

app.MapStaticAssets();

app.MapHealthChecks("/health");
app.MapGet("/api/version", (BuildInfo info) => info);
// Reports only whether secrets are configured (true/false). It never returns the values.
app.MapGet("/api/config/status", (IConfiguration configuration, IOptions<OktaSettings> okta) =>
    ConfigStatus.From(configuration.GetConnectionString("Postgres"), okta.Value));
app.MapGet("/api/tasks", (TaskService tasks) => tasks.GetAll());
app.MapPost("/api/tasks", (CreateTaskRequest request, TaskService tasks) =>
{
    try
    {
        var created = tasks.Add(request.Title);
        return Results.Created($"/api/tasks/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Makes the entry point visible to WebApplicationFactory<Program> in the test project.
public partial class Program { }

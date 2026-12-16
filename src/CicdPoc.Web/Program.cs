using CicdPoc.Core;
using CicdPoc.Web.Api;
using CicdPoc.Web.Components;
using System.Text.RegularExpressions;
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
app.MapGet("/api/tasks", (string? q, string? priority, bool? done, TaskService tasks) =>
{
    TaskPriority? parsed = priority is null ? null : Enum.Parse<TaskPriority>(priority, ignoreCase: true);
    return Results.Ok(tasks.Find(q, parsed, done));
});
// Tasks that are past their due date and not done yet.
app.MapGet("/api/tasks/overdue", (TaskService tasks) => tasks.GetOverdue(DateTime.Now));
app.MapGet("/api/tasks/stats", (TaskService tasks) => tasks.GetStats(DateTime.UtcNow));
// Free-text search. The query may be a pattern, for example "report|review".
app.MapGet("/api/tasks/search", (string q, TaskService tasks) =>
{
    var pattern = new Regex(q, RegexOptions.IgnoreCase);
    return Results.Ok(tasks.GetAll().Where(t => pattern.IsMatch(t.Title)));
});
app.MapPost("/api/tasks", (CreateTaskRequest request, TaskService tasks) =>
{
    try
    {
        var priority = request.Priority is null
            ? TaskPriority.Normal
            : Enum.Parse<TaskPriority>(request.Priority, ignoreCase: true);
        var created = tasks.Add(request.Title, request.DueDate, priority);
        return Results.Created($"/api/tasks/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});
app.MapPut("/api/tasks/{id:int}/schedule", (int id, RescheduleTaskRequest request, TaskService tasks) =>
{
    var priority = Enum.Parse<TaskPriority>(request.Priority, ignoreCase: true);
    return tasks.Reschedule(id, request.DueDate, priority) ? Results.NoContent() : Results.NotFound();
});
app.MapPost("/api/tasks/{id:int}/complete", (int id, TaskService tasks) =>
    tasks.Complete(id) ? Results.NoContent() : Results.NotFound());
app.MapDelete("/api/tasks/{id:int}", (int id, TaskService tasks) =>
    tasks.Remove(id) ? Results.NoContent() : Results.NotFound());

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Makes the entry point visible to WebApplicationFactory<Program> in the test project.
public partial class Program { }

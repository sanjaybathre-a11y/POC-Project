using System.Net;
using System.Net.Http.Json;
using CicdPoc.Core;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CicdPoc.Tests.Integration;

/// <summary>
/// Runs the real web app in memory. These form the "full test suite" in CI #2;
/// CI #1 runs only the fast unit tests.
/// </summary>
[Trait("Category", "Integration")]
public class WebAppTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public WebAppTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Health_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Version_ReturnsBuildInfo()
    {
        var info = await _client.GetFromJsonAsync<BuildInfo>("/api/version");

        Assert.NotNull(info);
        Assert.False(string.IsNullOrWhiteSpace(info.Version));
    }

    [Fact]
    public async Task HomePage_RendersTitle()
    {
        var html = await _client.GetStringAsync("/");

        Assert.Contains("CI/CD POC", html);
    }

    [Fact]
    public async Task TasksPage_Renders()
    {
        var response = await _client.GetAsync("/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Tasks", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PostTask_CreatesTaskThatCanBeListed()
    {
        var title = $"integration-{Guid.NewGuid():N}";

        var created = await _client.PostAsJsonAsync("/api/tasks", new { title });
        var tasks = await _client.GetFromJsonAsync<List<TaskItem>>("/api/tasks");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(tasks);
        Assert.Contains(tasks, t => t.Title == title);
    }

    [Fact]
    public async Task PostTask_WithEmptyTitle_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { title = "  " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostTask_WithDueDateAndPriority_ReturnsThemInTheList()
    {
        var due = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        var created = await _client.PostAsJsonAsync("/api/tasks",
            new { title = "Scheduled task", dueDate = due, priority = "High" });

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var item = await created.Content.ReadFromJsonAsync<TaskItem>();
        Assert.NotNull(item);
        Assert.Equal(TaskPriority.High, item!.Priority);
        Assert.Equal(due, item.DueDate);
    }

    [Fact]
    public async Task Stats_ReturnsCounts()
    {
        await _client.PostAsJsonAsync("/api/tasks", new { title = "Counted" });

        var stats = await _client.GetFromJsonAsync<TaskStats>("/api/tasks/stats");

        Assert.NotNull(stats);
        Assert.True(stats!.Total >= 1);
    }

    [Fact]
    public async Task CompleteAndDelete_ReturnNotFoundForUnknownId()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsync("/api/tasks/99999/complete", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.DeleteAsync("/api/tasks/99999")).StatusCode);
    }

    [Fact]
    public async Task Search_FindsMatchingTitle()
    {
        await _client.PostAsJsonAsync("/api/tasks", new { title = "Quarterly report" });

        var found = await _client.GetFromJsonAsync<List<TaskItem>>("/api/tasks/search?q=quarterly");

        Assert.NotNull(found);
        Assert.Contains(found!, t => t.Title == "Quarterly report");
    }

    [Fact]
    public async Task PostTask_WithUnknownPriority_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync("/api/tasks", new { title = "Bad priority", priority = "Urgent" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ListTasks_WithUnknownPriorityFilter_ReturnsBadRequest()
    {
        var response = await _client.GetAsync("/api/tasks?priority=Urgent");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

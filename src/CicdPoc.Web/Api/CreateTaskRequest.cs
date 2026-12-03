namespace CicdPoc.Web.Api;

/// <summary>Request body for <c>POST /api/tasks</c>.</summary>
public sealed record CreateTaskRequest(string? Title);

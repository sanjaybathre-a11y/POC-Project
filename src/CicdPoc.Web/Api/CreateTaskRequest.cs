namespace CicdPoc.Web.Api;

/// <summary>
/// Request body for <c>POST /api/tasks</c>. <c>Priority</c> is one of Low, Normal, High (default Normal).
/// <c>DueDate</c> is an ISO 8601 timestamp in UTC.
/// </summary>
public sealed record CreateTaskRequest(string? Title, DateTime? DueDate = null, string? Priority = null);

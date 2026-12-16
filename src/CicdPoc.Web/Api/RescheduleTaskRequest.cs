namespace CicdPoc.Web.Api;

/// <summary>Request body for <c>PUT /api/tasks/{id}/schedule</c>.</summary>
public sealed record RescheduleTaskRequest(DateTime? DueDate, string Priority);

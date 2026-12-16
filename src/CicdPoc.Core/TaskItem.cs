namespace CicdPoc.Core;

/// <summary>A single to-do item. Due date and priority are optional, so older callers keep working.</summary>
public sealed record TaskItem(
    int Id,
    string Title,
    bool IsDone,
    DateTime? DueDate = null,
    TaskPriority Priority = TaskPriority.Normal);

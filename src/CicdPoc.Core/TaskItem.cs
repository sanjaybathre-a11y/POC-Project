namespace CicdPoc.Core;

/// <summary>A single to-do item.</summary>
public sealed record TaskItem(int Id, string Title, bool IsDone);

namespace CicdPoc.Core;

/// <summary>How urgent a task is. The numeric value is used for sorting (higher = more urgent).</summary>
public enum TaskPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
}

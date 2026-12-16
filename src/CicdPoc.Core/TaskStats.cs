namespace CicdPoc.Core;

/// <summary>Counts shown in the task summary.</summary>
public sealed record TaskStats(int Total, int Done, int Open, int Overdue, int HighPriorityOpen);

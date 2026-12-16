namespace CicdPoc.Core;

/// <summary>
/// Thread-safe, in-memory task list. Deliberately simple: the point of this
/// repository is the CI/CD pipeline, not the domain.
/// </summary>
public sealed class TaskService
{
    public const int MaxTitleLength = 100;

    private readonly object _gate = new();
    private readonly List<TaskItem> _items = new();
    private int _nextId = 1;

    /// <summary>Returns a snapshot of all tasks, oldest first.</summary>
    public IReadOnlyList<TaskItem> GetAll()
    {
        lock (_gate)
        {
            return _items.ToList();
        }
    }

    /// <summary>Adds a task. Throws <see cref="ArgumentException"/> for an empty or too-long title.</summary>
    public TaskItem Add(string? title) => Add(title, null, TaskPriority.Normal);

    /// <summary>Adds a task with an optional due date (UTC) and a priority.</summary>
    public TaskItem Add(string? title, DateTime? dueDateUtc, TaskPriority priority)
    {
        var trimmed = title?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        if (trimmed.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Title must be {MaxTitleLength} characters or fewer.", nameof(title));
        }

        lock (_gate)
        {
            var item = new TaskItem(_nextId++, trimmed, IsDone: false, dueDateUtc, priority);
            _items.Add(item);
            return item;
        }
    }

    /// <summary>Marks a task as done. Returns false if the id is unknown.</summary>
    public bool Complete(int id)
    {
        lock (_gate)
        {
            var index = _items.FindIndex(t => t.Id == id);
            if (index < 0)
            {
                return false;
            }

            _items[index] = _items[index] with { IsDone = true };
            return true;
        }
    }

    /// <summary>Removes a task. Returns false if the id is unknown.</summary>
    public bool Remove(int id)
    {
        lock (_gate)
        {
            return _items.RemoveAll(t => t.Id == id) > 0;
        }
    }

    /// <summary>Returns open tasks whose due date is before <paramref name="now"/>, most overdue first.</summary>
    public IReadOnlyList<TaskItem> GetOverdue(DateTime now)
    {
        lock (_gate)
        {
            return _items
                .Where(t => !t.IsDone && t.DueDate is not null && t.DueDate < now)
                .OrderBy(t => t.DueDate)
                .ToList();
        }
    }

    /// <summary>Filters tasks. Every argument is optional; the title match ignores case.</summary>
    public IReadOnlyList<TaskItem> Find(string? text, TaskPriority? priority, bool? isDone)
    {
        lock (_gate)
        {
            return _items
                .Where(t => string.IsNullOrEmpty(text) || t.Title.Contains(text, StringComparison.OrdinalIgnoreCase))
                .Where(t => priority is null || t.Priority == priority)
                .Where(t => isDone is null || t.IsDone == isDone)
                .OrderByDescending(t => t.Priority)
                .ThenBy(t => t.Id)
                .ToList();
        }
    }

    /// <summary>Changes the due date and priority of a task. Returns false if the id is unknown.</summary>
    public bool Reschedule(int id, DateTime? dueDateUtc, TaskPriority priority)
    {
        var index = _items.FindIndex(t => t.Id == id);
        if (index < 0)
        {
            return false;
        }

        _items[index] = _items[index] with { DueDate = dueDateUtc, Priority = priority };
        return true;
    }

    /// <summary>Summary counts for the dashboard.</summary>
    public TaskStats GetStats(DateTime now)
    {
        lock (_gate)
        {
            var done = _items.Count(t => t.IsDone);
            return new TaskStats(
                Total: _items.Count,
                Done: done,
                Open: _items.Count - done,
                Overdue: _items.Count(t => !t.IsDone && t.DueDate is not null && t.DueDate < now),
                HighPriorityOpen: _items.Count(t => !t.IsDone && t.Priority == TaskPriority.High));
        }
    }
}

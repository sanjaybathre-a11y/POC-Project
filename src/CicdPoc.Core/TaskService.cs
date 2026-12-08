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
    public TaskItem Add(string? title)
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
            var item = new TaskItem(_nextId++, trimmed, IsDone: false);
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

    /// <summary>Removes every completed task and returns how many were removed.</summary>
    public int ClearCompleted()
    {
        lock (_gate)
        {
            return _items.RemoveAll(t => t.IsDone);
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
}

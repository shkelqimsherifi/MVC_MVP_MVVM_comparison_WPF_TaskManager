using PatternComparison.Core.Domain;

namespace PatternComparison.Core.Application;

public sealed class TaskApplicationService : ITaskService
{
    private readonly ITaskRepository _repository;

    public TaskApplicationService(ITaskRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public IReadOnlyList<TaskDto> GetTasks(TaskFilter filter)
    {
        var items = _repository.GetAll();
        var filtered = filter switch
        {
            TaskFilter.All => items,
            TaskFilter.Active => items.Where(item => !item.IsCompleted).ToArray(),
            TaskFilter.Completed => items.Where(item => item.IsCompleted).ToArray(),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unknown task filter.")
        };

        return filtered
            .OrderByDescending(item => item.CreatedUtc)
            .Select(ToDto)
            .ToArray();
    }

    public TaskDto AddTask(string title, string notes)
    {
        var normalizedTitle = NormalizeTitle(title);
        var normalizedNotes = NormalizeNotes(notes);
        var item = new TaskItem(Guid.NewGuid(), normalizedTitle, normalizedNotes, false, DateTime.UtcNow);
        _repository.Add(item);
        return ToDto(item);
    }

    public TaskDto UpdateTask(Guid id, string title, string notes)
    {
        var existing = _repository.GetById(id)
            ?? throw new KeyNotFoundException($"Task '{id}' was not found.");

        var updated = existing with
        {
            Title = NormalizeTitle(title),
            Notes = NormalizeNotes(notes)
        };
        _repository.Update(updated);
        return ToDto(updated);
    }

    public TaskDto SetCompleted(Guid id, bool isCompleted)
    {
        var existing = _repository.GetById(id)
            ?? throw new KeyNotFoundException($"Task '{id}' was not found.");

        var updated = existing with { IsCompleted = isCompleted };
        _repository.Update(updated);
        return ToDto(updated);
    }

    private static string NormalizeTitle(string? title)
    {
        var normalized = title?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            throw new ArgumentException("A task title is required.", nameof(title));
        }

        if (normalized.Length > 120)
        {
            throw new ArgumentException("A task title cannot exceed 120 characters.", nameof(title));
        }

        return normalized;
    }

    private static string NormalizeNotes(string? notes)
    {
        var normalized = notes?.Trim() ?? string.Empty;
        if (normalized.Length > 500)
        {
            throw new ArgumentException("Task notes cannot exceed 500 characters.", nameof(notes));
        }

        return normalized;
    }

    private static TaskDto ToDto(TaskItem item) => new(
        item.Id,
        item.Title,
        item.Notes,
        item.IsCompleted,
        item.CreatedUtc);
}

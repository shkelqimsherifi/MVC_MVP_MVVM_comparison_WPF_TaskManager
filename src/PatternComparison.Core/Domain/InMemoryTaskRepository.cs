namespace PatternComparison.Core.Domain;

/// <summary>
/// A deliberately small in-memory repository. Each pattern receives its own instance
/// so actions in one tab cannot affect the initial dataset of another pattern.
/// </summary>
public sealed class InMemoryTaskRepository : ITaskRepository
{
    private readonly object _gate = new();
    private readonly List<TaskItem> _items;

    public InMemoryTaskRepository(IEnumerable<TaskItem> seed)
    {
        ArgumentNullException.ThrowIfNull(seed);
        _items = seed.ToList();
    }

    public IReadOnlyList<TaskItem> GetAll()
    {
        lock (_gate)
        {
            return _items.ToArray();
        }
    }

    public TaskItem? GetById(Guid id)
    {
        lock (_gate)
        {
            return _items.FirstOrDefault(item => item.Id == id);
        }
    }

    public void Add(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        lock (_gate)
        {
            if (_items.Any(item => item.Id == task.Id))
            {
                throw new InvalidOperationException($"A task with ID '{task.Id}' already exists.");
            }

            _items.Add(task);
        }
    }

    public void Update(TaskItem task)
    {
        ArgumentNullException.ThrowIfNull(task);
        lock (_gate)
        {
            var index = _items.FindIndex(item => item.Id == task.Id);
            if (index < 0)
            {
                throw new KeyNotFoundException($"Task '{task.Id}' was not found.");
            }

            _items[index] = task;
        }
    }
}

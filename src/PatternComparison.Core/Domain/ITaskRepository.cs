namespace PatternComparison.Core.Domain;

public interface ITaskRepository
{
    IReadOnlyList<TaskItem> GetAll();
    TaskItem? GetById(Guid id);
    void Add(TaskItem task);
    void Update(TaskItem task);
}

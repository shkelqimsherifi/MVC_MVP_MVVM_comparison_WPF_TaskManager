using PatternComparison.Core.Domain;

namespace PatternComparison.Core.Application;

/// <summary>Identical application operations exposed to MVC, MVP, and MVVM.</summary>
public interface ITaskService
{
    IReadOnlyList<TaskDto> GetTasks(TaskFilter filter);
    TaskDto AddTask(string title, string notes);
    TaskDto UpdateTask(Guid id, string title, string notes);
    TaskDto SetCompleted(Guid id, bool isCompleted);
}

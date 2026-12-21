using PatternComparison.Core.Domain;

namespace PatternComparison.Core.Mvc;

/// <summary>The MVC View contract. It exposes UI input/output, not domain operations.</summary>
public interface IMvcTaskView
{
    string TitleInput { get; }
    string NotesInput { get; }
    TaskFilter SelectedFilter { get; }
    TaskDto? SelectedTask { get; }

    event EventHandler? AddRequested;
    event EventHandler? UpdateRequested;
    event EventHandler? CompleteRequested;
    event EventHandler? FilterChanged;
    event EventHandler? SelectionChanged;

    void DisplayTasks(IReadOnlyList<TaskDto> tasks);
    void SetEditor(TaskDto? task);
    void ClearEditor();
    void ShowFeedback(string message, bool isError);
}

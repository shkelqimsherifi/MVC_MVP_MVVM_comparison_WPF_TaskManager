using PatternComparison.Core.Domain;

namespace PatternComparison.Core.Mvp;

/// <summary>Passive View contract: the Presenter owns presentation decisions.</summary>
public interface IMvpTaskView
{
    string EnteredTitle { get; }
    string EnteredNotes { get; }
    TaskFilter CurrentFilter { get; }
    TaskDto? CurrentSelection { get; }

    event EventHandler? AddClicked;
    event EventHandler? UpdateClicked;
    event EventHandler? CompleteClicked;
    event EventHandler? FilterSelectionChanged;
    event EventHandler? TaskSelectionChanged;

    void RenderTaskList(IReadOnlyList<TaskDto> tasks);
    void PopulateEditor(string title, string notes);
    void ResetEditor();
    void DisplayMessage(string message, bool isError);
}

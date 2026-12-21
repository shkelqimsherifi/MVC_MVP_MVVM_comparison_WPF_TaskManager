using PatternComparison.Core.Application;

namespace PatternComparison.Core.Mvp;

/// <summary>
/// MVP Presenter using a Passive View. It receives View events and explicitly
/// supplies the View with all presentation state; the View has no service dependency.
/// </summary>
public sealed class MvpTaskPresenter
{
    private readonly IMvpTaskView _view;
    private readonly ITaskService _service;

    public MvpTaskPresenter(IMvpTaskView view, ITaskService service)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _service = service ?? throw new ArgumentNullException(nameof(service));

        _view.AddClicked += (_, _) => Execute(AddTask);
        _view.UpdateClicked += (_, _) => Execute(UpdateTask);
        _view.CompleteClicked += (_, _) => Execute(CompleteTask);
        _view.FilterSelectionChanged += (_, _) => Refresh();
        _view.TaskSelectionChanged += (_, _) => PopulateSelectedTask();
    }

    public void Start() => Refresh();

    private void AddTask()
    {
        _service.AddTask(_view.EnteredTitle, _view.EnteredNotes);
        _view.ResetEditor();
        Refresh();
        _view.DisplayMessage("Task added.", isError: false);
    }

    private void UpdateTask()
    {
        var selected = _view.CurrentSelection
            ?? throw new InvalidOperationException("Select a task before updating it.");

        _service.UpdateTask(selected.Id, _view.EnteredTitle, _view.EnteredNotes);
        Refresh();
        _view.DisplayMessage("Task updated.", isError: false);
    }

    private void CompleteTask()
    {
        var selected = _view.CurrentSelection
            ?? throw new InvalidOperationException("Select a task before completing it.");

        _service.SetCompleted(selected.Id, true);
        _view.ResetEditor();
        Refresh();
        _view.DisplayMessage("Task marked as completed.", isError: false);
    }

    private void PopulateSelectedTask()
    {
        var selected = _view.CurrentSelection;
        _view.PopulateEditor(selected?.Title ?? string.Empty, selected?.Notes ?? string.Empty);
    }

    private void Refresh() => _view.RenderTaskList(_service.GetTasks(_view.CurrentFilter));

    private void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            _view.DisplayMessage(exception.Message, isError: true);
        }
    }
}

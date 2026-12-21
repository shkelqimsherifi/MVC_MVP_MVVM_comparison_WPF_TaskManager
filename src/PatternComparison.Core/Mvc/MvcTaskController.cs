using PatternComparison.Core.Application;

namespace PatternComparison.Core.Mvc;

/// <summary>
/// MVC Controller: interprets View events, invokes the application service,
/// and asks the View to render the resulting state.
/// </summary>
public sealed class MvcTaskController
{
    private readonly IMvcTaskView _view;
    private readonly ITaskService _service;

    public MvcTaskController(IMvcTaskView view, ITaskService service)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _service = service ?? throw new ArgumentNullException(nameof(service));

        _view.AddRequested += (_, _) => Execute(AddTask);
        _view.UpdateRequested += (_, _) => Execute(UpdateTask);
        _view.CompleteRequested += (_, _) => Execute(CompleteTask);
        _view.FilterChanged += (_, _) => Refresh();
        _view.SelectionChanged += (_, _) => _view.SetEditor(_view.SelectedTask);
    }

    public void Initialize() => Refresh();

    private void AddTask()
    {
        _service.AddTask(_view.TitleInput, _view.NotesInput);
        _view.ClearEditor();
        Refresh();
        _view.ShowFeedback("Task added.", isError: false);
    }

    private void UpdateTask()
    {
        var selected = _view.SelectedTask
            ?? throw new InvalidOperationException("Select a task before updating it.");

        _service.UpdateTask(selected.Id, _view.TitleInput, _view.NotesInput);
        Refresh();
        _view.ShowFeedback("Task updated.", isError: false);
    }

    private void CompleteTask()
    {
        var selected = _view.SelectedTask
            ?? throw new InvalidOperationException("Select a task before completing it.");

        _service.SetCompleted(selected.Id, true);
        Refresh();
        _view.ClearEditor();
        _view.ShowFeedback("Task marked as completed.", isError: false);
    }

    private void Refresh() => _view.DisplayTasks(_service.GetTasks(_view.SelectedFilter));

    private void Execute(Action action)
    {
        try
        {
            action();
        }
        catch (Exception exception) when (
            exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            _view.ShowFeedback(exception.Message, isError: true);
        }
    }
}

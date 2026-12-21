using System.Collections.Specialized;
using PatternComparison.Core.Application;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvc;
using PatternComparison.Core.Mvp;
using PatternComparison.Core.Mvvm;

var checks = new (string Name, Action Run)[]
{
    ("Application service: identical seed and filters", CheckServiceSeedAndFilters),
    ("Application service: add, edit, complete, and validation", CheckServiceOperations),
    ("MVC Controller: add, edit, complete, and filter", CheckMvcFlow),
    ("MVP Presenter: add, edit, complete, and filter", CheckMvpFlow),
    ("MVVM ViewModel: commands, selection, and filter", CheckMvvmFlow)
};

var failures = new List<string>();
foreach (var check in checks)
{
    try
    {
        check.Run();
        Console.WriteLine($"PASS  {check.Name}");
    }
    catch (Exception exception)
    {
        failures.Add($"FAIL  {check.Name}: {exception.Message}");
        Console.WriteLine(failures[^1]);
    }
}

Console.WriteLine();
Console.WriteLine($"{checks.Length - failures.Count}/{checks.Length} checks passed.");
return failures.Count == 0 ? 0 : 1;

static void CheckServiceSeedAndFilters()
{
    var service = CreateService();
    Equal(3, service.GetTasks(TaskFilter.All).Count, "seed count");
    Equal(2, service.GetTasks(TaskFilter.Active).Count, "active count");
    Equal(1, service.GetTasks(TaskFilter.Completed).Count, "completed count");

    var otherService = CreateService();
    Equal(
        service.GetTasks(TaskFilter.All).Select(task => task.Id).OrderBy(id => id),
        otherService.GetTasks(TaskFilter.All).Select(task => task.Id).OrderBy(id => id),
        "pattern instances must start with matching seed IDs");
}

static void CheckServiceOperations()
{
    var service = CreateService();
    var created = service.AddTask("  New task  ", "  Note text  ");
    Equal("New task", created.Title, "trimmed title");
    Equal("Note text", created.Notes, "trimmed notes");

    var updated = service.UpdateTask(created.Id, "Edited title", "Edited notes");
    Equal("Edited title", updated.Title, "updated title");
    Equal("Edited notes", updated.Notes, "updated notes");

    var completed = service.SetCompleted(created.Id, true);
    True(completed.IsCompleted, "completed state");
    Equal(2, service.GetTasks(TaskFilter.Active).Count, "active count after completing new task");

    Throws<ArgumentException>(() => service.AddTask("   ", "notes"), "empty title must be rejected");
    Throws<KeyNotFoundException>(() => service.UpdateTask(Guid.NewGuid(), "x", "y"), "unknown ID must be rejected");
}

static void CheckMvcFlow()
{
    var view = new FakeMvcView();
    var controller = new MvcTaskController(view, CreateService());
    controller.Initialize();
    Equal(3, view.Tasks.Count, "initial display");

    view.TitleInputValue = "MVC-created task";
    view.NotesInputValue = "Added from the MVC tab";
    view.RaiseAdd();
    Equal(4, view.Tasks.Count, "add flow");

    var newTask = view.Tasks.Single(task => task.Title == "MVC-created task");
    view.SelectedTaskValue = newTask;
    view.TitleInputValue = "MVC-edited task";
    view.NotesInputValue = "Updated from the MVC tab";
    view.RaiseUpdate();
    True(view.LastFeedback.Contains("updated", StringComparison.OrdinalIgnoreCase), "update feedback");

    view.SelectedTaskValue = newTask with { Title = "MVC-edited task" };
    view.RaiseComplete();
    view.SelectedFilterValue = TaskFilter.Completed;
    view.RaiseFilter();
    True(view.Tasks.Any(task => task.Title == "MVC-edited task" && task.IsCompleted), "complete/filter flow");
}

static void CheckMvpFlow()
{
    var view = new FakeMvpView();
    var presenter = new MvpTaskPresenter(view, CreateService());
    presenter.Start();
    Equal(3, view.Tasks.Count, "initial display");

    view.EnteredTitleValue = "MVP-created task";
    view.EnteredNotesValue = "Added from the MVP tab";
    view.RaiseAdd();
    Equal(4, view.Tasks.Count, "add flow");

    var newTask = view.Tasks.Single(task => task.Title == "MVP-created task");
    view.CurrentSelectionValue = newTask;
    view.EnteredTitleValue = "MVP-edited task";
    view.EnteredNotesValue = "Updated from the MVP tab";
    view.RaiseUpdate();
    True(view.LastMessage.Contains("updated", StringComparison.OrdinalIgnoreCase), "update feedback");

    view.CurrentSelectionValue = newTask with { Title = "MVP-edited task" };
    view.RaiseComplete();
    view.CurrentFilterValue = TaskFilter.Completed;
    view.RaiseFilter();
    True(view.Tasks.Any(task => task.Title == "MVP-edited task" && task.IsCompleted), "complete/filter flow");
}

static void CheckMvvmFlow()
{
    var viewModel = new TaskWorkspaceViewModel(CreateService());
    Equal(3, viewModel.Tasks.Count, "initial display");
    False(viewModel.AddCommand.CanExecute(null), "add disabled without a title");

    viewModel.Title = "MVVM-created task";
    viewModel.Notes = "Added from the MVVM tab";
    True(viewModel.AddCommand.CanExecute(null), "add enabled with a title");
    viewModel.AddCommand.Execute(null);
    Equal(4, viewModel.Tasks.Count, "add flow");

    viewModel.SelectedTask = viewModel.Tasks.Single(task => task.Title == "MVVM-created task");
    var selectedId = viewModel.SelectedTask!.Id;
    var originalCollection = viewModel.Tasks;
    var collectionNotifications = 0;
    NotifyCollectionChangedAction? lastCollectionAction = null;
    viewModel.Tasks.CollectionChanged += (_, args) =>
    {
        collectionNotifications++;
        lastCollectionAction = args.Action;
    };
    viewModel.Title = "MVVM-edited task";
    viewModel.Notes = "Updated from the MVVM tab";
    viewModel.UpdateCommand.Execute(null);
    True(viewModel.Tasks.Any(task => task.Title == "MVVM-edited task"), "update flow");
    True(ReferenceEquals(originalCollection, viewModel.Tasks), "collection instance remains stable");
    Equal(1, collectionNotifications, "Update emits one collection notification");
    Equal(NotifyCollectionChangedAction.Reset, lastCollectionAction, "Update emits a Reset notification");
    Equal(selectedId, viewModel.SelectedTask?.Id, "selected task is restored");
    Equal("MVVM-edited task", viewModel.SelectedTask?.Title, "selected task title is refreshed");
    True(ReferenceEquals(viewModel.SelectedTask, viewModel.Tasks.Single(task => task.Id == selectedId)),
        "selected task references the refreshed collection item");

    viewModel.SelectedTask = viewModel.Tasks.Single(task => task.Title == "MVVM-edited task");
    viewModel.CompleteCommand.Execute(null);
    viewModel.Filter = TaskFilter.Completed;
    True(viewModel.Tasks.Any(task => task.Title == "MVVM-edited task" && task.IsCompleted), "complete/filter flow");
}

static ITaskService CreateService() =>
    new TaskApplicationService(new InMemoryTaskRepository(DemoSeed.Create()));

static void True(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException($"Expected true: {message}");
}

static void False(bool condition, string message) => True(!condition, message);

static void Equal<T>(T expected, T actual, string message)
{
    if (expected is System.Collections.IEnumerable expectedItems && actual is System.Collections.IEnumerable actualItems
        && expected is not string && actual is not string)
    {
        var left = expectedItems.Cast<object?>().ToArray();
        var right = actualItems.Cast<object?>().ToArray();
        if (!left.SequenceEqual(right))
        {
            throw new InvalidOperationException($"{message}: sequences differ.");
        }
        return;
    }

    if (!EqualityComparer<T>.Default.Equals(expected, actual))
    {
        throw new InvalidOperationException($"{message}: expected '{expected}', got '{actual}'.");
    }
}

static void Throws<TException>(Action action, string message) where TException : Exception
{
    try
    {
        action();
    }
    catch (TException)
    {
        return;
    }

    throw new InvalidOperationException($"Expected exception {typeof(TException).Name}: {message}");
}

sealed class FakeMvcView : IMvcTaskView
{
    public string TitleInputValue { get; set; } = string.Empty;
    public string NotesInputValue { get; set; } = string.Empty;
    public TaskFilter SelectedFilterValue { get; set; } = TaskFilter.All;
    public TaskDto? SelectedTaskValue { get; set; }
    public IReadOnlyList<TaskDto> Tasks { get; private set; } = [];
    public string LastFeedback { get; private set; } = string.Empty;

    public string TitleInput => TitleInputValue;
    public string NotesInput => NotesInputValue;
    public TaskFilter SelectedFilter => SelectedFilterValue;
    public TaskDto? SelectedTask => SelectedTaskValue;

    public event EventHandler? AddRequested;
    public event EventHandler? UpdateRequested;
    public event EventHandler? CompleteRequested;
    public event EventHandler? FilterChanged;
    public event EventHandler? SelectionChanged { add { } remove { } }

    public void DisplayTasks(IReadOnlyList<TaskDto> tasks) => Tasks = tasks;
    public void SetEditor(TaskDto? task) => SelectedTaskValue = task;
    public void ClearEditor() { TitleInputValue = string.Empty; NotesInputValue = string.Empty; SelectedTaskValue = null; }
    public void ShowFeedback(string message, bool isError) => LastFeedback = message;

    public void RaiseAdd() => AddRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseUpdate() => UpdateRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseComplete() => CompleteRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseFilter() => FilterChanged?.Invoke(this, EventArgs.Empty);
}

sealed class FakeMvpView : IMvpTaskView
{
    public string EnteredTitleValue { get; set; } = string.Empty;
    public string EnteredNotesValue { get; set; } = string.Empty;
    public TaskFilter CurrentFilterValue { get; set; } = TaskFilter.All;
    public TaskDto? CurrentSelectionValue { get; set; }
    public IReadOnlyList<TaskDto> Tasks { get; private set; } = [];
    public string LastMessage { get; private set; } = string.Empty;

    public string EnteredTitle => EnteredTitleValue;
    public string EnteredNotes => EnteredNotesValue;
    public TaskFilter CurrentFilter => CurrentFilterValue;
    public TaskDto? CurrentSelection => CurrentSelectionValue;

    public event EventHandler? AddClicked;
    public event EventHandler? UpdateClicked;
    public event EventHandler? CompleteClicked;
    public event EventHandler? FilterSelectionChanged;
    public event EventHandler? TaskSelectionChanged { add { } remove { } }

    public void RenderTaskList(IReadOnlyList<TaskDto> tasks) => Tasks = tasks;
    public void PopulateEditor(string title, string notes) { EnteredTitleValue = title; EnteredNotesValue = notes; }
    public void ResetEditor() { EnteredTitleValue = string.Empty; EnteredNotesValue = string.Empty; CurrentSelectionValue = null; }
    public void DisplayMessage(string message, bool isError) => LastMessage = message;

    public void RaiseAdd() => AddClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseUpdate() => UpdateClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseComplete() => CompleteClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseFilter() => FilterSelectionChanged?.Invoke(this, EventArgs.Empty);
}

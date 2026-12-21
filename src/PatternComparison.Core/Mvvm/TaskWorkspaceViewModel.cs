using System.Collections.ObjectModel;
using System.Diagnostics;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using PatternComparison.Core.Application;
using PatternComparison.Core.Domain;

namespace PatternComparison.Core.Mvvm;

/// <summary>
/// MVVM ViewModel: exposes bindable state and commands. It has no reference to
/// WPF controls or to the View itself.
/// </summary>
public sealed class TaskWorkspaceViewModel : INotifyPropertyChanged
{
    private readonly ITaskService _service;
    private readonly Action<MvvmUpdateDiagnostic>? _diagnosticSink;
    private int _collectionChangedNotifications;
    private int _propertyChangedNotifications;
    private int _commandStateNotifications;
    private string _title = string.Empty;
    private string _notes = string.Empty;
    private string _feedback = "Ready.";
    private bool _hasError;
    private TaskFilter _filter = TaskFilter.All;
    private TaskDto? _selectedTask;

    public TaskWorkspaceViewModel(ITaskService service, Action<MvvmUpdateDiagnostic>? diagnosticSink = null)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _diagnosticSink = diagnosticSink;

        AddCommand = new RelayCommand(AddTask, () => !string.IsNullOrWhiteSpace(Title));
        UpdateCommand = new RelayCommand(UpdateTask, () => SelectedTask is not null && !string.IsNullOrWhiteSpace(Title));
        CompleteCommand = new RelayCommand(CompleteTask, () => SelectedTask is { IsCompleted: false });

        if (_diagnosticSink is not null)
        {
            Tasks.CollectionChanged += (_, _) => _collectionChangedNotifications++;
            PropertyChanged += (_, _) => _propertyChangedNotifications++;
            AddCommand.CanExecuteChanged += (_, _) => _commandStateNotifications++;
            UpdateCommand.CanExecuteChanged += (_, _) => _commandStateNotifications++;
            CompleteCommand.CanExecuteChanged += (_, _) => _commandStateNotifications++;
        }

        Refresh();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ResettableObservableCollection<TaskDto> Tasks { get; } = [];

    public IReadOnlyList<TaskFilterOption> FilterOptions { get; } =
    [
        new("All", TaskFilter.All),
        new("Active", TaskFilter.Active),
        new("Completed", TaskFilter.Completed)
    ];

    public RelayCommand AddCommand { get; }
    public RelayCommand UpdateCommand { get; }
    public RelayCommand CompleteCommand { get; }

    public string Title
    {
        get => _title;
        set
        {
            if (SetField(ref _title, value ?? string.Empty))
            {
                RaiseCommandStates();
            }
        }
    }

    public string Notes
    {
        get => _notes;
        set => SetField(ref _notes, value ?? string.Empty);
    }

    public string Feedback
    {
        get => _feedback;
        private set => SetField(ref _feedback, value);
    }

    public bool HasError
    {
        get => _hasError;
        private set => SetField(ref _hasError, value);
    }

    public TaskFilter Filter
    {
        get => _filter;
        set
        {
            if (SetField(ref _filter, value))
            {
                Refresh();
            }
        }
    }

    public TaskDto? SelectedTask
    {
        get => _selectedTask;
        set
        {
            if (SetField(ref _selectedTask, value))
            {
                if (value is not null)
                {
                    Title = value.Title;
                    Notes = value.Notes;
                }
                else
                {
                    Title = string.Empty;
                    Notes = string.Empty;
                }

                RaiseCommandStates();
            }
        }
    }

    private void AddTask()
    {
        try
        {
            _service.AddTask(Title, Notes);
            SelectedTask = null;
            Refresh();
            SetFeedback("Task added.");
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            SetFeedback(exception.Message, isError: true);
        }
    }

    private void UpdateTask()
    {
        var totalWatch = _diagnosticSink is null ? null : Stopwatch.StartNew();
        var serviceMs = 0d;
        var getTasksMs = 0d;
        var collectionReplaceMs = 0d;
        var selectionRestoreMs = 0d;
        var commandStateMs = 0d;
        _collectionChangedNotifications = 0;
        _propertyChangedNotifications = 0;
        _commandStateNotifications = 0;

        if (SelectedTask is null)
        {
            SetFeedback("Select a task before updating it.", isError: true);
            return;
        }

        try
        {
            var serviceWatch = _diagnosticSink is null ? null : Stopwatch.StartNew();
            _service.UpdateTask(SelectedTask.Id, Title, Notes);
            if (serviceWatch is not null) serviceMs = serviceWatch.Elapsed.TotalMilliseconds;

            Refresh((stage, elapsed) =>
            {
                switch (stage)
                {
                    case "GetTasks": getTasksMs = elapsed; break;
                    case "CollectionReplace": collectionReplaceMs = elapsed; break;
                    case "SelectionRestore": selectionRestoreMs = elapsed; break;
                    case "CommandStateNotifications": commandStateMs = elapsed; break;
                }
            });

            // Refresh already restores SelectedTask by its stable ID against the refreshed
            // collection. A second lookup/assignment here is redundant and is deliberately
            // omitted in v0.4.6 so its cost can be isolated in the diagnostic rerun.

            SetFeedback("Task updated.");
            if (totalWatch is not null)
            {
                _diagnosticSink?.Invoke(new MvvmUpdateDiagnostic(
                    serviceMs, getTasksMs, collectionReplaceMs,
                    selectionRestoreMs, commandStateMs, totalWatch.Elapsed.TotalMilliseconds,
                    _collectionChangedNotifications, _propertyChangedNotifications, _commandStateNotifications));
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or KeyNotFoundException)
        {
            SetFeedback(exception.Message, isError: true);
            if (totalWatch is not null)
            {
                _diagnosticSink?.Invoke(new MvvmUpdateDiagnostic(
                    serviceMs, getTasksMs, collectionReplaceMs,
                    selectionRestoreMs, commandStateMs, totalWatch.Elapsed.TotalMilliseconds,
                    _collectionChangedNotifications, _propertyChangedNotifications, _commandStateNotifications));
            }
        }
    }

    private void CompleteTask()
    {
        if (SelectedTask is null)
        {
            SetFeedback("Select a task before completing it.", isError: true);
            return;
        }

        try
        {
            _service.SetCompleted(SelectedTask.Id, true);
            SelectedTask = null;
            Refresh();
            SetFeedback("Task marked as completed.");
        }
        catch (Exception exception) when (exception is InvalidOperationException or KeyNotFoundException)
        {
            SetFeedback(exception.Message, isError: true);
        }
    }

    private void Refresh(Action<string, double>? stageSink = null)
    {
        var selectedId = SelectedTask?.Id;
        var watch = stageSink is null ? null : Stopwatch.StartNew();
        var items = _service.GetTasks(Filter);
        if (watch is not null) stageSink?.Invoke("GetTasks", watch.Elapsed.TotalMilliseconds);

        watch = stageSink is null ? null : Stopwatch.StartNew();
        Tasks.ReplaceAll(items);
        if (watch is not null) stageSink?.Invoke("CollectionReplace", watch.Elapsed.TotalMilliseconds);

        watch = stageSink is null ? null : Stopwatch.StartNew();
        if (selectedId is not null)
        {
            SelectedTask = Tasks.FirstOrDefault(task => task.Id == selectedId.Value);
        }
        if (watch is not null) stageSink?.Invoke("SelectionRestore", watch.Elapsed.TotalMilliseconds);

        watch = stageSink is null ? null : Stopwatch.StartNew();
        RaiseCommandStates();
        if (watch is not null) stageSink?.Invoke("CommandStateNotifications", watch.Elapsed.TotalMilliseconds);
    }

    private void SetFeedback(string message, bool isError = false)
    {
        Feedback = message;
        HasError = isError;
    }

    private void RaiseCommandStates()
    {
        AddCommand.RaiseCanExecuteChanged();
        UpdateCommand.RaiseCanExecuteChanged();
        CompleteCommand.RaiseCanExecuteChanged();
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed record MvvmUpdateDiagnostic(double ServiceMs, double GetTasksMs, double CollectionReplaceMs,
    double SelectionRestoreMs, double CommandStateNotificationsMs,
    double ViewModelUpdateTotalMs, int CollectionChangedNotifications, int PropertyChangedNotifications,
    int CommandStateNotifications);

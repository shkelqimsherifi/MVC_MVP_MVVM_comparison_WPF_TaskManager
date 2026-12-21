using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvc;

namespace PatternComparison.Wpf.Views;

/// <summary>
/// MVC View: contains visual controls and raises semantic UI events. It does not
/// call the application service or contain task-management decisions.
/// </summary>
public partial class MvcTaskView : UserControl, IMvcTaskView
{
    private Guid? _benchmarkTargetId;

    public MvcTaskView() => InitializeComponent();

    public string TitleInput => TitleBox.Text;
    public string NotesInput => NotesBox.Text;
    public TaskFilter SelectedFilter => ReadFilter();
    public TaskDto? SelectedTask => TaskGrid.SelectedItem as TaskDto;

    public event EventHandler? AddRequested;
    public event EventHandler? UpdateRequested;
    public event EventHandler? CompleteRequested;
    public event EventHandler? FilterChanged;
    public event EventHandler? SelectionChanged;

    public void DisplayTasks(IReadOnlyList<TaskDto> tasks) => TaskGrid.ItemsSource = tasks.ToArray();

    public void SetEditor(TaskDto? task)
    {
        TitleBox.Text = task?.Title ?? string.Empty;
        NotesBox.Text = task?.Notes ?? string.Empty;
    }

    public void ClearEditor()
    {
        TaskGrid.SelectedItem = null;
        TitleBox.Clear();
        NotesBox.Clear();
    }

    public void ShowFeedback(string message, bool isError)
    {
        FeedbackText.Text = message;
        FeedbackText.Foreground = isError ? Brushes.Firebrick : Brushes.DarkSlateGray;
    }

    private TaskFilter ReadFilter()
    {
        var tag = (FilterBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        return Enum.TryParse<TaskFilter>(tag, ignoreCase: true, out var filter)
            ? filter
            : TaskFilter.All;
    }

    internal void PrepareBenchmarkInput(string title, string notes)
    {
        TitleBox.Text = title;
        NotesBox.Text = notes;
    }

    internal void PrepareBenchmarkSelection()
    {
        var target = TaskGrid.Items.Cast<TaskDto>().First(task => !task.IsCompleted);
        _benchmarkTargetId = target.Id;
        TaskGrid.SelectedItem = target;
    }

    internal void InvokeBenchmarkAdd() => AddButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    internal void InvokeBenchmarkUpdate() => UpdateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    internal void InvokeBenchmarkComplete() => CompleteButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    internal void InvokeBenchmarkFilter() => FilterBox.SelectedIndex = 1;

    internal int BenchmarkVisibleCount => TaskGrid.Items.Count;
    internal bool BenchmarkContains(string title) => TaskGrid.Items.Cast<TaskDto>().Any(task => task.Title == title);
    internal bool BenchmarkTargetIsCompleted => _benchmarkTargetId is not null && TaskGrid.Items.Cast<TaskDto>().Any(task => task.Id == _benchmarkTargetId.Value && task.IsCompleted);

    private void AddButton_Click(object sender, RoutedEventArgs e) => AddRequested?.Invoke(this, EventArgs.Empty);
    private void UpdateButton_Click(object sender, RoutedEventArgs e) => UpdateRequested?.Invoke(this, EventArgs.Empty);
    private void CompleteButton_Click(object sender, RoutedEventArgs e) => CompleteRequested?.Invoke(this, EventArgs.Empty);
    private void FilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => FilterChanged?.Invoke(this, EventArgs.Empty);
    private void TaskGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => SelectionChanged?.Invoke(this, EventArgs.Empty);
}

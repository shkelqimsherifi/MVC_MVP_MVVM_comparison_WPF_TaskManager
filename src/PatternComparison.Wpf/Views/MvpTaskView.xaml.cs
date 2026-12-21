using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvp;

namespace PatternComparison.Wpf.Views;

/// <summary>Passive MVP View. All task and presentation decisions belong to the Presenter.</summary>
public partial class MvpTaskView : UserControl, IMvpTaskView
{
    private Guid? _benchmarkTargetId;

    public MvpTaskView() => InitializeComponent();

    public string EnteredTitle => TitleBox.Text;
    public string EnteredNotes => NotesBox.Text;
    public TaskFilter CurrentFilter => ReadFilter();
    public TaskDto? CurrentSelection => TaskGrid.SelectedItem as TaskDto;

    public event EventHandler? AddClicked;
    public event EventHandler? UpdateClicked;
    public event EventHandler? CompleteClicked;
    public event EventHandler? FilterSelectionChanged;
    public event EventHandler? TaskSelectionChanged;

    public void RenderTaskList(IReadOnlyList<TaskDto> tasks) => TaskGrid.ItemsSource = tasks.ToArray();

    public void PopulateEditor(string title, string notes)
    {
        TitleBox.Text = title;
        NotesBox.Text = notes;
    }

    public void ResetEditor()
    {
        TaskGrid.SelectedItem = null;
        TitleBox.Clear();
        NotesBox.Clear();
    }

    public void DisplayMessage(string message, bool isError)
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

    private void AddButton_Click(object sender, RoutedEventArgs e) => AddClicked?.Invoke(this, EventArgs.Empty);
    private void UpdateButton_Click(object sender, RoutedEventArgs e) => UpdateClicked?.Invoke(this, EventArgs.Empty);
    private void CompleteButton_Click(object sender, RoutedEventArgs e) => CompleteClicked?.Invoke(this, EventArgs.Empty);
    private void FilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) => FilterSelectionChanged?.Invoke(this, EventArgs.Empty);
    private void TaskGrid_SelectionChanged(object sender, SelectionChangedEventArgs e) => TaskSelectionChanged?.Invoke(this, EventArgs.Empty);
}

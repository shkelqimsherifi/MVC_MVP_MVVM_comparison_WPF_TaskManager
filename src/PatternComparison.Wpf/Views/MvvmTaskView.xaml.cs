using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using PatternComparison.Core.Domain;

namespace PatternComparison.Wpf.Views;

/// <summary>MVVM View: bindings and commands connect it to the ViewModel.</summary>
public partial class MvvmTaskView : UserControl
{
    private Guid? _benchmarkTargetId;

    public MvvmTaskView() => InitializeComponent();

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

    // Raising ClickEvent directly bypasses ButtonBase.OnClick and therefore does not
    // execute a bound ICommand. Invoke through the WPF automation peer so the real
    // button click pipeline (including command CanExecute/Execute) is exercised.
    internal void InvokeBenchmarkAdd() => InvokeButton(AddButton);
    internal void InvokeBenchmarkUpdate() => InvokeButton(UpdateButton);
    internal void InvokeBenchmarkComplete() => InvokeButton(CompleteButton);

    private static void InvokeButton(Button button)
    {
        var peer = new ButtonAutomationPeer(button);
        ((IInvokeProvider)peer).Invoke();
    }
    internal void InvokeBenchmarkFilter() => FilterBox.SelectedIndex = 1;

    internal int BenchmarkVisibleCount => TaskGrid.Items.Count;
    internal bool BenchmarkContains(string title) => TaskGrid.Items.Cast<TaskDto>().Any(task => task.Title == title);
    internal bool BenchmarkTargetIsCompleted => _benchmarkTargetId is not null && TaskGrid.Items.Cast<TaskDto>().Any(task => task.Id == _benchmarkTargetId.Value && task.IsCompleted);
}

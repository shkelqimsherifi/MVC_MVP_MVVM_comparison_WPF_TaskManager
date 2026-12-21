using PatternComparison.Core.Application;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvc;
using PatternComparison.Core.Mvp;
using PatternComparison.Core.Mvvm;

namespace PatternComparison.Wpf;

public partial class MainWindow : System.Windows.Window
{
    public MainWindow()
    {
        InitializeComponent();

        var mvcController = new MvcTaskController(MvcView, CreateTaskService());
        mvcController.Initialize();

        var mvpPresenter = new MvpTaskPresenter(MvpView, CreateTaskService());
        mvpPresenter.Start();

        MvvmView.DataContext = new TaskWorkspaceViewModel(CreateTaskService());
    }

    private static ITaskService CreateTaskService() =>
        new TaskApplicationService(new InMemoryTaskRepository(DemoSeed.Create()));
}

namespace PatternComparison.Wpf;

public partial class App : System.Windows.Application
{
    protected override async void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Contains("--ui-benchmark", StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                await WpfUiBenchmarkRunner.RunAsync(e.Args);
                Shutdown(0);
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                Shutdown(1);
            }

            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }
}

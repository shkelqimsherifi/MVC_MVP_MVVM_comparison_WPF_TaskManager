using System.IO;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using PatternComparison.Core.Application;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvc;
using PatternComparison.Core.Mvp;
using PatternComparison.Core.Mvvm;
using PatternComparison.Wpf.Views;

namespace PatternComparison.Wpf;

/// <summary>
/// Measures real WPF control/event/binding updates. Setup is outside the timed interval;
/// the timer stops after Dispatcher ApplicationIdle has been reached. This is not a
/// measurement of physical display presentation or a hardware frame-paint timestamp.
/// </summary>
internal static class WpfUiBenchmarkRunner
{
    private static readonly string[] Patterns = ["MVC", "MVP", "MVVM"];
    private static readonly string[] Operations = ["Add", "Update", "Complete", "Filter"];

    public static async Task RunAsync(string[] args)
    {
        var options = ParseOptions(args);
        var outputDirectory = Path.GetFullPath(options.OutputDirectory);
        Directory.CreateDirectory(outputDirectory);

        var rows = new List<SampleRow>();
        var host = new Window
        {
            Title = "WPF UI benchmark - running",
            Width = 1120,
            Height = 760,
            MinWidth = 900,
            MinHeight = 640,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = true
        };

        host.Show();
        await WaitForUiAsync(host);

        try
        {
            foreach (var size in options.Sizes)
            {
                foreach (var operation in Operations)
                {
                    for (var sampleIndex = -options.Warmup; sampleIndex < options.Samples; sampleIndex++)
                    {
                        var order = Enumerable.Range(0, Patterns.Length)
                            .Select(offset => Patterns[(offset + Math.Max(sampleIndex, 0)) % Patterns.Length]);

                        foreach (var pattern in order)
                        {
                            host.Title = $"WPF UI benchmark - {pattern} / {operation} / {size} tasks / " +
                                         $"{sampleIndex + options.Warmup + 1} of {options.Samples + options.Warmup}";

                            var seed = DemoSeed.CreateBenchmark(size);
                            var service = new TaskApplicationService(new InMemoryTaskRepository(seed));
                            var title = $"UI benchmark task {Guid.NewGuid():N}";
                            var view = CreateView(pattern, service);
                            host.Content = view.Control;
                            await WaitForUiAsync(host);

                            view.Prepare(operation, title);
                            await WaitForUiAsync(host);

                            var started = Stopwatch.GetTimestamp();
                            view.Invoke(operation);
                            await WaitForUiAsync(host);
                            var elapsedMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;

                            if (!view.Validate(operation, title, size))
                            {
                                throw new InvalidOperationException(
                                    $"UI benchmark validation failed: {pattern}/{operation}/{size}, sample {sampleIndex + 1}.");
                            }

                            if (sampleIndex >= 0)
                            {
                                rows.Add(new SampleRow(
                                    pattern, size, operation, sampleIndex + 1, elapsedMs,
                                    DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture)));
                            }
                        }
                    }
                }
            }
        }
        finally
        {
            host.Close();
        }

        WriteCsv(Path.Combine(outputDirectory, "wpf-ui-samples.csv"), rows);
        WriteSummary(Path.Combine(outputDirectory, "wpf-ui-summary.csv"), rows);
        WriteMetadata(Path.Combine(outputDirectory, "wpf-ui-environment.json"), options);

        Console.WriteLine($"WPF UI benchmark completed: {rows.Count} measured samples.");
        Console.WriteLine($"Output directory: {outputDirectory}");
    }

    private static BenchmarkView CreateView(string pattern, ITaskService service)
    {
        switch (pattern)
        {
            case "MVC":
            {
                var view = new MvcTaskView();
                var controller = new MvcTaskController(view, service);
                controller.Initialize();
                return new BenchmarkView(view,
                    (operation, title) =>
                    {
                        if (operation is "Update" or "Complete") view.PrepareBenchmarkSelection();
                        if (operation is "Add" or "Update") view.PrepareBenchmarkInput(title, "Measured WPF UI update.");
                    },
                    operation => Invoke(view, operation),
                    (operation, title, size) => Validate(view.BenchmarkVisibleCount, view.BenchmarkContains(title),
                        view.BenchmarkTargetIsCompleted, operation, size, title));
            }
            case "MVP":
            {
                var view = new MvpTaskView();
                var presenter = new MvpTaskPresenter(view, service);
                presenter.Start();
                return new BenchmarkView(view,
                    (operation, title) =>
                    {
                        if (operation is "Update" or "Complete") view.PrepareBenchmarkSelection();
                        if (operation is "Add" or "Update") view.PrepareBenchmarkInput(title, "Measured WPF UI update.");
                    },
                    operation => Invoke(view, operation),
                    (operation, title, size) => Validate(view.BenchmarkVisibleCount, view.BenchmarkContains(title),
                        view.BenchmarkTargetIsCompleted, operation, size, title));
            }
            case "MVVM":
            {
                var view = new MvvmTaskView { DataContext = new TaskWorkspaceViewModel(service) };
                return new BenchmarkView(view,
                    (operation, title) =>
                    {
                        if (operation is "Update" or "Complete") view.PrepareBenchmarkSelection();
                        if (operation is "Add" or "Update") view.PrepareBenchmarkInput(title, "Measured WPF UI update.");
                    },
                    operation => Invoke(view, operation),
                    (operation, title, size) => Validate(view.BenchmarkVisibleCount, view.BenchmarkContains(title),
                        view.BenchmarkTargetIsCompleted, operation, size, title));
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(pattern));
        }
    }

    private static void Invoke(MvcTaskView view, string operation)
    {
        switch (operation)
        {
            case "Add": view.InvokeBenchmarkAdd(); break;
            case "Update": view.InvokeBenchmarkUpdate(); break;
            case "Complete": view.InvokeBenchmarkComplete(); break;
            case "Filter": view.InvokeBenchmarkFilter(); break;
        }
    }

    private static void Invoke(MvpTaskView view, string operation)
    {
        switch (operation)
        {
            case "Add": view.InvokeBenchmarkAdd(); break;
            case "Update": view.InvokeBenchmarkUpdate(); break;
            case "Complete": view.InvokeBenchmarkComplete(); break;
            case "Filter": view.InvokeBenchmarkFilter(); break;
        }
    }

    private static void Invoke(MvvmTaskView view, string operation)
    {
        switch (operation)
        {
            case "Add": view.InvokeBenchmarkAdd(); break;
            case "Update": view.InvokeBenchmarkUpdate(); break;
            case "Complete": view.InvokeBenchmarkComplete(); break;
            case "Filter": view.InvokeBenchmarkFilter(); break;
        }
    }

    private static bool Validate(int visibleCount, bool containsTitle, bool targetIsCompleted,
        string operation, int size, string title) => operation switch
    {
        "Add" => visibleCount == size + 1 && containsTitle,
        "Update" => containsTitle,
        "Complete" => targetIsCompleted,
        "Filter" => visibleCount == Enumerable.Range(0, size).Count(index => index % 3 != 0),
        _ => false
    };

    private static async Task WaitForUiAsync(Window host)
    {
        await host.Dispatcher.InvokeAsync(static () => { }, DispatcherPriority.ApplicationIdle).Task;
    }

    private static Options ParseOptions(string[] args)
    {
        int ReadInt(string name, int fallback)
        {
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out var value)
                ? value : fallback;
        }

        string ReadString(string name, string fallback)
        {
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        var sizes = ReadString("--sizes", "3,100,1000,10000")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => int.Parse(value, CultureInfo.InvariantCulture))
            .ToArray();
        var samples = ReadInt("--samples", 30);
        var warmup = ReadInt("--warmup", 5);
        if (samples < 1 || warmup < 0 || sizes.Length == 0 || sizes.Any(size => size < 3))
        {
            throw new ArgumentException("Use --samples >= 1, --warmup >= 0, and --sizes with values >= 3.");
        }

        return new Options(samples, warmup, sizes, ReadString("--output", "artifacts/wpf-ui"));
    }

    private static void WriteCsv(string path, IReadOnlyList<SampleRow> rows)
    {
        var builder = new StringBuilder("Pattern,DatasetSize,Operation,Sample,ElapsedMs,RunUtc\n");
        foreach (var row in rows)
        {
            builder.Append(Csv(row.Pattern)).Append(',')
                .Append(row.DatasetSize).Append(',')
                .Append(Csv(row.Operation)).Append(',')
                .Append(row.Sample).Append(',')
                .Append(row.ElapsedMs.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Csv(row.RunUtc)).AppendLine();
        }
        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    private static void WriteSummary(string path, IReadOnlyList<SampleRow> rows)
    {
        var builder = new StringBuilder("Pattern,DatasetSize,Operation,Samples,MeanMs,MedianMs,P95Ms,StdDevMs\n");
        foreach (var group in rows.GroupBy(row => (row.Pattern, row.DatasetSize, row.Operation))
                     .OrderBy(group => group.Key.DatasetSize).ThenBy(group => group.Key.Operation).ThenBy(group => group.Key.Pattern))
        {
            var values = group.Select(row => row.ElapsedMs).Order().ToArray();
            var mean = values.Average();
            var variance = values.Average(value => Math.Pow(value - mean, 2));
            builder.Append(Csv(group.Key.Pattern)).Append(',')
                .Append(group.Key.DatasetSize).Append(',')
                .Append(Csv(group.Key.Operation)).Append(',')
                .Append(values.Length).Append(',')
                .Append(mean.ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Percentile(values, 0.50).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Percentile(values, 0.95).ToString("F6", CultureInfo.InvariantCulture)).Append(',')
                .Append(Math.Sqrt(variance).ToString("F6", CultureInfo.InvariantCulture)).AppendLine();
        }
        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    private static double Percentile(double[] sorted, double percentile)
    {
        var index = Math.Clamp((int)Math.Ceiling(percentile * sorted.Length) - 1, 0, sorted.Length - 1);
        return sorted[index];
    }

    private static void WriteMetadata(string path, Options options)
    {
#if DEBUG
        const string configuration = "Debug";
#else
        const string configuration = "Release";
#endif
        var metadata = new
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            MachineName = Environment.MachineName,
            OSDescription = RuntimeInformation.OSDescription,
            FrameworkDescription = RuntimeInformation.FrameworkDescription,
            RuntimeVersion = Environment.Version.ToString(),
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            BuildConfiguration = configuration,
            SamplesPerScenario = options.Samples,
            WarmupPerScenario = options.Warmup,
            DatasetSizes = options.Sizes,
            MeasurementBoundary = "Actual WPF UserControl, control event/command path, and Dispatcher ApplicationIdle completion; excludes window/view setup and does not prove physical display paint."
        };
        File.WriteAllText(path, JsonSerializer.Serialize(metadata, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

    private sealed record Options(int Samples, int Warmup, int[] Sizes, string OutputDirectory);
    private sealed record SampleRow(string Pattern, int DatasetSize, string Operation, int Sample,
        double ElapsedMs, string RunUtc);

    private sealed record BenchmarkView(
        UserControl Control,
        Action<string, string> Prepare,
        Action<string> Invoke,
        Func<string, string, int, bool> Validate);
}

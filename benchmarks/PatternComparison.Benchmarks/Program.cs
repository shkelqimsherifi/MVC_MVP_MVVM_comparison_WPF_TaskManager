using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using PatternComparison.Core.Application;
using PatternComparison.Core.Domain;
using PatternComparison.Core.Mvc;
using PatternComparison.Core.Mvp;
using PatternComparison.Core.Mvvm;

var options = Options.Parse(args);
var rows = new List<ResultRow>();
var sampleRows = new List<SampleRow>();
var patterns = new[] { "MVC", "MVP", "MVVM" };
var operations = new[] { "Add", "Update", "Complete", "Filter" };
var runUtc = DateTimeOffset.UtcNow;

#if DEBUG
var buildConfiguration = "Debug";
#else
var buildConfiguration = "Release";
#endif

Console.WriteLine("MVC / MVP / MVVM presentation-logic benchmark v0.3");
Console.WriteLine("Each sample starts from the same reset seed; setup and validation are outside the timed interval.");
Console.WriteLine("This is not end-to-end WPF UI latency.");
Console.WriteLine($"Runs: {options.Runs}; warm-up: {options.Warmup}; samples/run: {options.Iterations}; sizes: {string.Join(",", options.Sizes)}; order offset: {options.OrderOffset}");

for (var sizeIndex = 0; sizeIndex < options.Sizes.Length; sizeIndex++)
{
    var size = options.Sizes[sizeIndex];
    for (var operationIndex = 0; operationIndex < operations.Length; operationIndex++)
    {
        var operation = operations[operationIndex];
        for (var run = 1; run <= options.Runs; run++)
        {
            var scenarios = patterns.ToDictionary(
                pattern => pattern,
                pattern => Scenario.Create(pattern, size));

            // Warm-up uses valid, independently reset operations and is excluded from results.
            foreach (var pattern in patterns)
            {
                var scenario = scenarios[pattern];
                for (var i = 0; i < options.Warmup; i++)
                {
                    scenario.Prepare(operation);
                    scenario.Execute(operation);
                    scenario.Validate(operation);
                }
            }

            var samples = patterns.ToDictionary(p => p, _ => new List<double>());
            var allocatedBytes = patterns.ToDictionary(p => p, _ => 0L);
            for (var sample = 0; sample < options.Iterations; sample++)
            {
                // Rotate the first pattern each sample and each independent run.
                var offset = (options.OrderOffset + run - 1 + sample + sizeIndex + operationIndex) % patterns.Length;
                for (var position = 0; position < patterns.Length; position++)
                {
                    var pattern = patterns[(offset + position) % patterns.Length];
                    var scenario = scenarios[pattern];

                    scenario.Prepare(operation); // reset state and select a valid target outside timing
                    var beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                    var started = Stopwatch.GetTimestamp();
                    scenario.Execute(operation);
                    var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - beforeBytes;

                    scenario.Validate(operation); // ensure the operation really happened, outside timing
                    samples[pattern].Add(elapsed);
                    allocatedBytes[pattern] += bytes;
                    sampleRows.Add(new SampleRow(run, pattern, size, operation, sample + 1,
                        elapsed, bytes, runUtc.ToString("O", CultureInfo.InvariantCulture),
                        Environment.MachineName, RuntimeInformation.OSDescription,
                        RuntimeInformation.FrameworkDescription, Environment.Version.ToString(),
                        RuntimeInformation.ProcessArchitecture.ToString(), Environment.ProcessorCount,
                        buildConfiguration));
                }
            }

            foreach (var pattern in patterns)
            {
                var values = samples[pattern].ToArray();
                Array.Sort(values);
                var mean = values.Average();
                var variance = values.Select(x => (x - mean) * (x - mean)).Average();
                var row = new ResultRow(
                    run, pattern, size, operation, options.Iterations,
                    mean, Median(values), Percentile(values, 0.95), Math.Sqrt(variance),
                    (double)allocatedBytes[pattern] / options.Iterations,
                    mean <= 0 ? 0 : 1000d / mean,
                    runUtc.ToString("O", CultureInfo.InvariantCulture),
                    Environment.MachineName,
                    RuntimeInformation.OSDescription,
                    RuntimeInformation.FrameworkDescription,
                    Environment.Version.ToString(),
                    RuntimeInformation.ProcessArchitecture.ToString(),
                    Environment.ProcessorCount,
                    buildConfiguration,
                    $"Rotating MVC/MVP/MVVM order (offset {options.OrderOffset}); reset before every sample");
                rows.Add(row);
                Console.WriteLine($"run {run} {pattern,-4} {size,6:N0} {operation,-8} median={row.MedianMs,10:F5} ms  p95={row.P95Ms,10:F5} ms  alloc={row.AllocatedBytesPerOperation,10:F1} B/op");
            }
        }
    }
}

var output = Path.GetFullPath(options.Output);
Directory.CreateDirectory(Path.GetDirectoryName(output)!);
await File.WriteAllTextAsync(output, ToCsv(rows));
var sampleOutput = Path.Combine(Path.GetDirectoryName(output)!,
    Path.GetFileNameWithoutExtension(output) + ".samples.csv");
await File.WriteAllTextAsync(sampleOutput, ToSampleCsv(sampleRows));
Console.WriteLine();
Console.WriteLine($"Per-run summary CSV written to: {output}");
Console.WriteLine($"Per-sample raw observations CSV written to: {sampleOutput}");
Console.WriteLine("The CSV includes run and environment metadata. Preserve it unchanged as raw evidence.");
Console.WriteLine("Interpretation remains limited to presentation-logic paths with representative fake-View update work.");

static double Median(double[] sorted) => sorted.Length % 2 == 0
    ? (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2
    : sorted[sorted.Length / 2];

static double Percentile(double[] sorted, double percentile)
{
    if (sorted.Length == 1) return sorted[0];
    var index = (int)Math.Ceiling(percentile * sorted.Length) - 1;
    return sorted[Math.Clamp(index, 0, sorted.Length - 1)];
}

static string Csv(string value) => "\"" + value.Replace("\"", "\"\"") + "\"";

static string ToCsv(IEnumerable<ResultRow> rows)
{
    var header = "Run,Pattern,DatasetSize,Operation,Iterations,MeanMs,MedianMs,P95Ms,StdDevMs,AllocatedBytesPerOperation,ApproxOperationsPerSecond,RunUtc,MachineName,OSDescription,FrameworkDescription,RuntimeVersion,ProcessArchitecture,ProcessorCount,BuildConfiguration,PatternOrderPolicy";
    var lines = new List<string> { header };
    lines.AddRange(rows.Select(r => string.Join(",", new[]
    {
        r.Run.ToString(CultureInfo.InvariantCulture),
        Csv(r.Pattern),
        r.DatasetSize.ToString(CultureInfo.InvariantCulture),
        Csv(r.Operation),
        r.Iterations.ToString(CultureInfo.InvariantCulture),
        r.MeanMs.ToString("R", CultureInfo.InvariantCulture),
        r.MedianMs.ToString("R", CultureInfo.InvariantCulture),
        r.P95Ms.ToString("R", CultureInfo.InvariantCulture),
        r.StdDevMs.ToString("R", CultureInfo.InvariantCulture),
        r.AllocatedBytesPerOperation.ToString("R", CultureInfo.InvariantCulture),
        r.ApproxOperationsPerSecond.ToString("R", CultureInfo.InvariantCulture),
        Csv(r.RunUtc), Csv(r.MachineName), Csv(r.OSDescription), Csv(r.FrameworkDescription),
        Csv(r.RuntimeVersion), Csv(r.ProcessArchitecture), r.ProcessorCount.ToString(CultureInfo.InvariantCulture),
        Csv(r.BuildConfiguration), Csv(r.PatternOrderPolicy)
    })));
    return string.Join(Environment.NewLine, lines) + Environment.NewLine;
}

static string ToSampleCsv(IEnumerable<SampleRow> rows)
{
    var header = "Run,Pattern,DatasetSize,Operation,Sample,ElapsedMs,AllocatedBytes,RunUtc,MachineName,OSDescription,FrameworkDescription,RuntimeVersion,ProcessArchitecture,ProcessorCount,BuildConfiguration";
    var lines = new List<string> { header };
    lines.AddRange(rows.Select(r => string.Join(",", new[]
    {
        r.Run.ToString(CultureInfo.InvariantCulture), Csv(r.Pattern),
        r.DatasetSize.ToString(CultureInfo.InvariantCulture), Csv(r.Operation),
        r.Sample.ToString(CultureInfo.InvariantCulture),
        r.ElapsedMs.ToString("R", CultureInfo.InvariantCulture),
        r.AllocatedBytes.ToString(CultureInfo.InvariantCulture),
        Csv(r.RunUtc), Csv(r.MachineName), Csv(r.OSDescription),
        Csv(r.FrameworkDescription), Csv(r.RuntimeVersion), Csv(r.ProcessArchitecture),
        r.ProcessorCount.ToString(CultureInfo.InvariantCulture), Csv(r.BuildConfiguration)
    })));
    return string.Join(Environment.NewLine, lines) + Environment.NewLine;
}

internal sealed record SampleRow(
    int Run, string Pattern, int DatasetSize, string Operation, int Sample,
    double ElapsedMs, long AllocatedBytes, string RunUtc, string MachineName,
    string OSDescription, string FrameworkDescription, string RuntimeVersion,
    string ProcessArchitecture, int ProcessorCount, string BuildConfiguration);

internal sealed record ResultRow(
    int Run, string Pattern, int DatasetSize, string Operation, int Iterations,
    double MeanMs, double MedianMs, double P95Ms, double StdDevMs,
    double AllocatedBytesPerOperation, double ApproxOperationsPerSecond,
    string RunUtc, string MachineName, string OSDescription, string FrameworkDescription,
    string RuntimeVersion, string ProcessArchitecture, int ProcessorCount,
    string BuildConfiguration, string PatternOrderPolicy);

internal sealed record Options(int Runs, int Iterations, int Warmup, int[] Sizes, string Output, int OrderOffset)
{
    public static Options Parse(string[] args)
    {
        int ReadInt(string name, int fallback)
        {
            var index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length &&
                   int.TryParse(args[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0
                ? value : fallback;
        }

        var sizesIndex = Array.IndexOf(args, "--sizes");
        var sizes = sizesIndex >= 0 && sizesIndex + 1 < args.Length
            ? args[sizesIndex + 1].Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => int.Parse(x, CultureInfo.InvariantCulture)).Where(x => x > 0).Distinct().ToArray()
            : new[] { 3, 100, 1_000, 10_000 };
        if (sizes.Length == 0) throw new ArgumentException("--sizes must contain at least one positive integer.");

        var offsetIndex = Array.IndexOf(args, "--order-offset");
        var orderOffset = offsetIndex >= 0 && offsetIndex + 1 < args.Length &&
                          int.TryParse(args[offsetIndex + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedOffset) && parsedOffset >= 0
            ? parsedOffset % 3 : 0;

        var outputIndex = Array.IndexOf(args, "--output");
        var output = outputIndex >= 0 && outputIndex + 1 < args.Length
            ? args[outputIndex + 1] : "artifacts/benchmark-results-v0.3.csv";

        return new Options(ReadInt("--runs", 5), ReadInt("--iterations", 500),
            ReadInt("--warmup", 100), sizes, output, orderOffset);
    }
}

internal sealed class Scenario
{
    private readonly string _pattern;
    private readonly int _size;
    private readonly ResettableRepository _repository;
    private readonly ITaskService _service;
    private readonly BenchMvcView? _mvcView;
    private readonly BenchMvpView? _mvpView;
    private readonly TaskWorkspaceViewModel? _viewModel;

    private Scenario(string pattern, int size, ResettableRepository repository, ITaskService service,
        BenchMvcView? mvcView, BenchMvpView? mvpView, TaskWorkspaceViewModel? viewModel)
    {
        _pattern = pattern;
        _size = size;
        _repository = repository;
        _service = service;
        _mvcView = mvcView;
        _mvpView = mvpView;
        _viewModel = viewModel;
    }

    public static Scenario Create(string pattern, int size)
    {
        var seed = Enumerable.Range(0, size).Select(i => new TaskItem(
            GuidFromInt(i + 1), $"Task {i + 1}", $"Benchmark task {i + 1}", i % 3 == 2,
            DateTime.UnixEpoch.AddSeconds(i))).ToArray();
        var repository = new ResettableRepository(seed);
        var service = new TaskApplicationService(repository);

        if (pattern == "MVC")
        {
            var view = new BenchMvcView();
            var controller = new MvcTaskController(view, service);
            controller.Initialize();
            return new Scenario(pattern, size, repository, service, view, null, null);
        }

        if (pattern == "MVP")
        {
            var view = new BenchMvpView();
            var presenter = new MvpTaskPresenter(view, service);
            presenter.Start();
            return new Scenario(pattern, size, repository, service, null, view, null);
        }

        var viewModel = new TaskWorkspaceViewModel(service);
        return new Scenario(pattern, size, repository, service, null, null, viewModel);
    }

    public void Prepare(string operation)
    {
        _repository.Reset();

        var selected = _service.GetTasks(TaskFilter.All)
            .First(task => operation != "Complete" || !task.IsCompleted);

        if (_mvcView is not null)
        {
            _mvcView.SelectedFilter = TaskFilter.All;
            _mvcView.SelectedTask = selected;
            _mvcView.TitleInput = operation == "Add" ? "Benchmark added" : "Benchmark updated";
            _mvcView.NotesInput = "Benchmark notes";
            if (operation == "Filter") _mvcView.SelectedFilter = TaskFilter.Active;
            _mvcView.ResetObservation();
        }
        else if (_mvpView is not null)
        {
            _mvpView.CurrentFilter = TaskFilter.All;
            _mvpView.CurrentSelection = selected;
            _mvpView.EnteredTitle = operation == "Add" ? "Benchmark added" : "Benchmark updated";
            _mvpView.EnteredNotes = "Benchmark notes";
            if (operation == "Filter") _mvpView.CurrentFilter = TaskFilter.Active;
            _mvpView.ResetObservation();
        }
        else
        {
            // Force a fresh bindable collection even when Filter was already All.
            _viewModel!.Filter = _viewModel.Filter == TaskFilter.All ? TaskFilter.Active : TaskFilter.All;
            _viewModel.Filter = TaskFilter.All;
            _viewModel.SelectedTask = _viewModel.Tasks.First(task => task.Id == selected.Id);
            _viewModel.Title = operation == "Add" ? "Benchmark added" : "Benchmark updated";
            _viewModel.Notes = "Benchmark notes";
        }
    }

    public void Execute(string operation)
    {
        if (_mvcView is not null)
        {
            switch (operation)
            {
                case "Add": _mvcView.RaiseAdd(); break;
                case "Update": _mvcView.RaiseUpdate(); break;
                case "Complete": _mvcView.RaiseComplete(); break;
                case "Filter": _mvcView.RaiseFilter(); break;
            }
        }
        else if (_mvpView is not null)
        {
            switch (operation)
            {
                case "Add": _mvpView.RaiseAdd(); break;
                case "Update": _mvpView.RaiseUpdate(); break;
                case "Complete": _mvpView.RaiseComplete(); break;
                case "Filter": _mvpView.RaiseFilter(); break;
            }
        }
        else
        {
            switch (operation)
            {
                case "Add": _viewModel!.AddCommand.Execute(null); break;
                case "Update": _viewModel!.UpdateCommand.Execute(null); break;
                case "Complete": _viewModel!.CompleteCommand.Execute(null); break;
                case "Filter": _viewModel!.Filter = TaskFilter.Active; break;
            }
        }
    }

    public void Validate(string operation)
    {
        var tasks = _service.GetTasks(TaskFilter.All);
        var valid = operation switch
        {
            "Add" => tasks.Count == _size + 1 && tasks.Any(t => t.Title == "Benchmark added"),
            "Update" => tasks.Any(t => t.Title == "Benchmark updated"),
            "Complete" => tasks.Count(t => t.IsCompleted) == (_size / 3) + 1,
            "Filter" => CurrentDisplayedCount() == tasks.Count(t => !t.IsCompleted),
            _ => false
        };

        if (!valid)
        {
            var feedback = _mvcView?.LastMessage ?? _mvpView?.LastMessage ?? _viewModel?.Feedback ?? "No feedback";
            throw new InvalidOperationException($"{_pattern} {operation} validation failed. Feedback: {feedback}");
        }
    }

    private int CurrentDisplayedCount() =>
        _mvcView?.DisplayedTasks.Count ?? _mvpView?.DisplayedTasks.Count ?? _viewModel!.Tasks.Count;

    private static Guid GuidFromInt(int value)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(value).CopyTo(bytes, 0);
        return new Guid(bytes);
    }
}

internal sealed class ResettableRepository : ITaskRepository
{
    private readonly TaskItem[] _seed;
    private readonly List<TaskItem> _items;

    public ResettableRepository(IEnumerable<TaskItem> seed)
    {
        _seed = seed.ToArray();
        _items = _seed.ToList();
    }

    public void Reset()
    {
        _items.Clear();
        _items.AddRange(_seed);
    }

    public IReadOnlyList<TaskItem> GetAll() => _items.ToArray();
    public TaskItem? GetById(Guid id) => _items.FirstOrDefault(item => item.Id == id);
    public void Add(TaskItem task) => _items.Add(task);

    public void Update(TaskItem task)
    {
        var index = _items.FindIndex(item => item.Id == task.Id);
        if (index < 0) throw new KeyNotFoundException($"Task '{task.Id}' was not found.");
        _items[index] = task;
    }
}

internal sealed class BenchMvcView : IMvcTaskView
{
    public string TitleInput { get; set; } = "Benchmark task";
    public string NotesInput { get; set; } = "Benchmark notes";
    public TaskFilter SelectedFilter { get; set; } = TaskFilter.All;
    public TaskDto? SelectedTask { get; set; }
    public IReadOnlyList<TaskDto> DisplayedTasks { get; private set; } = Array.Empty<TaskDto>();
    public string LastMessage { get; private set; } = "";
    public event EventHandler? AddRequested;
    public event EventHandler? UpdateRequested;
    public event EventHandler? CompleteRequested;
    public event EventHandler? FilterChanged;
    public event EventHandler? SelectionChanged;

    public void DisplayTasks(IReadOnlyList<TaskDto> tasks) => DisplayedTasks = tasks.ToArray();
    public void SetEditor(TaskDto? task) { TitleInput = task?.Title ?? ""; NotesInput = task?.Notes ?? ""; }
    public void ClearEditor() { SelectedTask = null; TitleInput = ""; NotesInput = ""; }
    public void ShowFeedback(string message, bool isError) => LastMessage = isError ? "ERROR: " + message : message;
    public void ResetObservation() { LastMessage = ""; DisplayedTasks = Array.Empty<TaskDto>(); }
    public void RaiseAdd() => AddRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseUpdate() => UpdateRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseComplete() => CompleteRequested?.Invoke(this, EventArgs.Empty);
    public void RaiseFilter() => FilterChanged?.Invoke(this, EventArgs.Empty);
}

internal sealed class BenchMvpView : IMvpTaskView
{
    public string EnteredTitle { get; set; } = "Benchmark task";
    public string EnteredNotes { get; set; } = "Benchmark notes";
    public TaskFilter CurrentFilter { get; set; } = TaskFilter.All;
    public TaskDto? CurrentSelection { get; set; }
    public IReadOnlyList<TaskDto> DisplayedTasks { get; private set; } = Array.Empty<TaskDto>();
    public string LastMessage { get; private set; } = "";
    public event EventHandler? AddClicked;
    public event EventHandler? UpdateClicked;
    public event EventHandler? CompleteClicked;
    public event EventHandler? FilterSelectionChanged;
    public event EventHandler? TaskSelectionChanged;

    public void RenderTaskList(IReadOnlyList<TaskDto> tasks) => DisplayedTasks = tasks.ToArray();
    public void PopulateEditor(string title, string notes) { EnteredTitle = title; EnteredNotes = notes; }
    public void ResetEditor() { CurrentSelection = null; EnteredTitle = ""; EnteredNotes = ""; }
    public void DisplayMessage(string message, bool isError) => LastMessage = isError ? "ERROR: " + message : message;
    public void ResetObservation() { LastMessage = ""; DisplayedTasks = Array.Empty<TaskDto>(); }
    public void RaiseAdd() => AddClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseUpdate() => UpdateClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseComplete() => CompleteClicked?.Invoke(this, EventArgs.Empty);
    public void RaiseFilter() => FilterSelectionChanged?.Invoke(this, EventArgs.Empty);
}

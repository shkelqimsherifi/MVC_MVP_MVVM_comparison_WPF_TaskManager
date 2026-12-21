# MVC vs. MVP vs. MVVM — C# Practical Demonstrator

A small Windows desktop task-management application that demonstrates three presentation-layer patterns using the **same WPF UI technology**, the same task domain, and the same operations.

## Selected implementation environment

- **Language:** C#
- **Runtime:** .NET 10 LTS (`net10.0` / `net10.0-windows`)
- **UI framework:** Windows Presentation Foundation (WPF)
- **Target OS:** Windows 10/11
- **External NuGet dependencies:** none

.NET 10 was selected instead of the newer .NET 11 STS release to use the current LTS line for a stable academic demonstration. Microsoft's support policy lists .NET 10 as LTS and .NET 11 as STS; both are active as of December 2026. See [Microsoft's .NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy).

WPF is a Windows-only desktop framework. It is selected here because it allows all three pattern demonstrations to use one UI framework and visual control set, while supporting the binding and command mechanisms that are central to a typical MVVM implementation. MVC and MVP are implemented explicitly over that same WPF surface rather than switching to ASP.NET MVC, Blazor, or another UI stack. This reduces (but does not eliminate) framework differences between variants.

## Features held constant

Each tab starts from an identical independent in-memory dataset and supports the same user operations:

1. Display tasks.
2. Add a task.
3. Edit the selected task.
4. Mark a task complete.
5. Filter by All, Active, or Completed.

Each tab has an isolated repository. This means changing a task in one tab does not change the data in the other tabs. The initial seed records are identical, allowing the user to perform the same interaction sequence in each pattern without cross-condition contamination.

## Pattern mapping

| Pattern | Main implementation | View interaction |
|---|---|---|
| MVC | `MvcTaskController` | The WPF View raises semantic events; the Controller interprets them, calls the application service, and asks the View to render state. |
| MVP | `MvpTaskPresenter` (Passive View) | The View implements `IMvpTaskView`; the Presenter owns presentation decisions and explicitly populates or resets the View. |
| MVVM | `TaskWorkspaceViewModel` | WPF bindings connect View properties to ViewModel state; `ICommand` implementations expose Add, Update, and Complete actions. |

The common domain and application-service code lives in `PatternComparison.Core`. The presentation classes are separate so the pattern-specific responsibilities remain visible.

## Repository layout

```text
PatternComparison.sln
src/
  PatternComparison.Core/
    Domain/       Task entity, filter, repository, and shared seed
    Application/  Shared task service and operations
    Mvc/          MVC View contract and Controller
    Mvp/          Passive View contract and Presenter
    Mvvm/         ViewModel, resettable collection, and RelayCommand
  PatternComparison.Wpf/
    Views/        Three WPF views with the same visible controls
    MainWindow   Three-tab host and isolated service instances
tests/
  PatternComparison.Checks/  Package-free logic verification runner
benchmarks/
  PatternComparison.Benchmarks/  Package-free presentation-logic benchmark and CSV export
docs/
  ARCHITECTURE.md
  MANUAL-TEST-PLAN.md
  VALIDATION-STATUS.md
```

## Run on Windows

Install the .NET 10 SDK and the .NET 10 Windows Desktop Runtime. From this directory:

```powershell
dotnet run --project .\src\PatternComparison.Wpf\PatternComparison.Wpf.csproj
```

Run the package-free logic checks:

```powershell
dotnet run --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj
```

Run independent Release process repetitions (recommended before the WPF UI stage):

```powershell
.\scripts\Run-Independent-ReleaseBenchmarks.ps1 -IndependentLaunches 5 -Iterations 500 -Warmup 100 -Sizes "3,100,1000,10000"
```

The script captures machine/runtime metadata, builds once, then launches five separate benchmark processes with rotated starting-order offsets. It saves per-launch summary and raw-sample CSVs plus logs under `artifacts\independent-release\` and packages them as `artifacts\independent-release-results.zip`. See `docs/INDEPENDENT-RELEASE-RUNS.md`.

Run the actual WPF UI latency benchmark in Release mode:

```powershell
dotnet build .\PatternComparison.sln -c Release
dotnet run -c Release --project .\src\PatternComparison.Wpf\PatternComparison.Wpf.csproj -- --ui-benchmark --samples 30 --warmup 5 --sizes 3,100,1000,10000 --output artifacts\wpf-ui
```

For three independent fresh-process repetitions, use:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Independent-Wpf-UiBenchmarks.ps1 -IndependentLaunches 3 -Samples 30 -Warmup 5 -Sizes "3,100,1000,10000"
```

This mode uses the real WPF UserControls and their actual click/selection, controller/presenter, ViewModel command/binding, DataGrid, and Dispatcher update paths. It records action-to-Dispatcher-ApplicationIdle latency; this is not a physical display paint measurement. Setup and initial data loading are outside the timed interval. See `docs/WPF-UI-BENCHMARK.md` for the protocol and limitations.

Run the corrected presentation-logic benchmark in Release mode:

```powershell
dotnet run -c Release --project .\benchmarks\PatternComparison.Benchmarks\PatternComparison.Benchmarks.csproj -- --runs 5 --iterations 500 --warmup 100 --sizes 3,100,1000,10000 --output artifacts\benchmark-results-v0.3.csv
```

The corrected harness resets the same seed before every warm-up and measured sample, prepares the same valid target and input outside the timed interval, validates that each operation actually succeeded, and rotates MVC/MVP/MVVM execution order across samples and runs. MVC and MVP fake Views materialize displayed task lists into arrays, matching the corresponding WPF View methods; MVVM updates its `ObservableCollection` through the existing ViewModel refresh path. It reports per-run mean, median, p95, standard deviation, allocated bytes per operation, and approximate operations per second. It writes both a per-run summary CSV and a per-sample observations CSV (`*.samples.csv`) with runtime and machine metadata.

**Measurement boundary:** this harness times synchronous presentation-logic paths using lightweight fake Views for MVC/MVP and direct commands/properties for MVVM. It does not include actual WPF controls, rendering, Dispatcher scheduling, user-perceived latency, process startup, CPU utilization, or per-pattern process memory. Do not label these values as end-to-end UI performance or use them to claim that one architecture is universally faster. The shared application service and resettable in-memory repository work are included in each path. Review `docs/BENCHMARK-PROTOCOL.md` and preserve both CSV files unchanged with the experiment.

The verification runner covers the shared service and all three presentation implementations. It is intentionally a console program rather than a third-party test-framework project, so it does not require external NuGet packages.

## Limits and interpretation

- This is a **structural and functional demonstrator**, not a production task-management system.
- Persistence is in-memory only; data resets when the application closes.
- Authentication, multi-user concurrency, cloud sync, and database persistence are out of scope.
- The included console benchmark measures preliminary presentation-logic paths and allocations only. It does not measure WPF UI responsiveness, rendering, CPU utilization, process memory, startup, or isolated binary size. Do not infer those outcomes from its CSV.
- WPF is Windows-only. These results cannot be transferred automatically to web, iOS, Android, MAUI, or other UI frameworks.
- The shared application service makes the domain operations identical. The pattern-specific difference is the presentation coordination mechanism.

## Final comparative WPF benchmark release (v0.4.8)

This release combines the v0.4.6 production implementation (including the MVVM bulk-reset collection refresh and single selection-restoration path) with the unchanged, uninstrumented WPF comparative benchmark runner and independent-process script from v0.4.3. The separate MVVM diagnostic runner and its launch script are intentionally excluded from this release. Historical diagnostic reports remain in docs/ for research traceability; their measurements must not be merged with the comparative benchmark dataset.

Run the final package from Windows PowerShell 5.1 or PowerShell 7:

```powershell
dotnet run -c Release --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Independent-Wpf-UiBenchmarks.ps1 -IndependentLaunches 3 -Samples 30 -Warmup 5 -Sizes "3,100,1000,10000"
```

Expected output: three fresh Release processes; 1,440 measured observations and 48 summary rows per process; 4,320 raw observations and 144 per-process summary rows across all launches. Each process also records environment metadata and a process log under artifacts\wpf-ui-independent\run-XX\.

The benchmark times programmatically initiated WPF actions through Dispatcher ApplicationIdle. It is not a physical mouse-to-photon or monitor scan-out measurement. Report medians and p95 values, preserve every raw observation, show per-process results as well as pooled summaries, and retain all outliers. Do not interpret the three launches as 4,320 independent process-level replications; samples are nested within three independent process runs.

The v0.4.7.1 diagnostic source was reported by the user as building successfully and passing 5/5 package-free logic checks. This v0.4.8 release removes only the diagnostic runner/entry point and diagnostic launch script; the clean v0.4.8 package still requires a fresh Windows Release build, 5/5 logic-check run, and final comparative benchmark execution before its outputs are treated as final paper evidence.

See docs/FINAL-WPF-BENCHMARK-RELEASE.md and docs/WPF-UI-BENCHMARK.md for the final protocol and interpretation boundary.

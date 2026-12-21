# Validation status

**Snapshot:** 8 December 2026

## Existing application status

The user previously reported that all three WPF tabs worked on Windows and that the package-free logic verification runner passed all five checks. This is user-reported validation of the prior application version; it is not an independently reproduced result in this authoring environment.

## Benchmark harness v0.3 and independent Release repetitions

- The v0.3 console harness resets identical seed state before every sample, validates successful operations, rotates pattern order, and exports summary and raw samples.
- The user supplied Release data from five independent process launches. Its CSV structure and per-sample scenario coverage were verified separately in chat.
- The independent Release result set does not measure actual WPF controls, Dispatcher scheduling, physical display presentation, startup, CPU, or process memory.

## Actual WPF UI latency harness — source implementation added, Windows validation pending

Added an opt-in `--ui-benchmark` mode to the WPF application. It:

- Instantiates the production MVC, MVP Passive View, and MVVM UserControls with the existing production controller, presenter, or ViewModel.
- Uses actual WPF Button click and ComboBox selection routed events, the actual MVC/MVP event paths, and the MVVM command/binding path.
- Creates a fresh deterministic in-memory service and UserControl for each sample; setup, input preparation, and initial loading are outside the timed interval.
- Times from the UI action to WPF Dispatcher `ApplicationIdle`, then validates that the operation succeeded.
- Rotates pattern order and exports raw sample CSV, summary CSV (mean, median, p95, standard deviation), and environment JSON.
- Uses 30 measured samples and 5 warm-ups per pattern/operation/dataset size by default.

Measurement boundary: this is programmatically initiated WPF UI interaction latency through Dispatcher completion. It is not a physical mouse-to-photon measurement and does not prove that the display has painted a frame. Startup and process-level memory/CPU are not included.

Added `scripts/Run-Independent-Wpf-UiBenchmarks.ps1` to build Release once and execute three fresh WPF benchmark processes, keeping each launch's outputs and process log separate.

## Static checks completed in this authoring environment

- All project and XAML XML files parsed successfully.
- Changed C# files passed basic delimiter-balance checks.
- The source package structure and XAML control names were inspected.

## Not completed in this authoring environment

- No `dotnet`, C# compiler, or PowerShell executable is available here.
- The new WPF benchmark code has not been compiled or executed on Windows.
- The new Dispatcher timing path, WPF command/binding interactions, and operation validations remain pending Windows validation.

## Required Windows validation

1. Run `dotnet build .\PatternComparison.sln -c Release`.
2. Run the existing logic checks: `dotnet run --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj`.
3. Run the WPF UI benchmark in three independent processes using `scripts\Run-Independent-Wpf-UiBenchmarks.ps1` (or run the app manually three times).
4. Verify each launch creates 1,440 raw observations and 48 summary rows with the default parameters.
5. Check that no operation-validation exception occurred and that all metadata files report `BuildConfiguration=Release`.
6. Preserve the three output folders, process logs, exact command, `dotnet --info`, Windows build, CPU, RAM, and power mode.

Do not cite the new WPF UI numbers in the paper until compilation, execution, and output validation pass on Windows.


## v0.4.5 MVVM bulk-reset experiment — diagnostic run completed

The user ran the v0.4.5 diagnostic script successfully on Windows in three independent Release processes, with 30 measured samples per process, five warm-ups, and 10,000 tasks (90 measured samples total). The script's Release build gate passed, and the diagnostic runner validated the updated task for every sample. Each sample emitted exactly one `CollectionChanged` notification. The pooled outer action-to-Dispatcher-ApplicationIdle median was 165.699 ms (p95 439.399 ms); the pooled ViewModel Update median was 26.179 ms (p95 247.841 ms). A high-latency subgroup remained in 17/90 observations. Full analysis is recorded in the project benchmarking plan.

The standalone package-free functional-check runner was not executed in the committed v0.4.5 results, so its 5/5 result is not yet established for that package. The uninstrumented cross-pattern WPF benchmark has also not yet been rerun after the optimization. Instrumented diagnostic timings must not be mixed with the v0.4.3 uninstrumented MVC/MVP/MVVM baseline.

## v0.4.6 controlled selection-lookup experiment — Windows validation pending

The v0.4.6 change removes only the redundant post-`Refresh()` `SelectedTask` lookup/assignment. `Refresh()` already captures the selected task ID and restores the matching refreshed DTO after `ReplaceAll`. The functional check additionally asserts that the selected ViewModel object is the exact refreshed object in the bound collection, while retaining checks for stable collection identity, one Reset notification, selected ID, and updated title.

The package has passed static source and archive checks in the authoring environment, but no .NET SDK/Windows WPF runtime is available here. Run the Release build, standalone functional checks, and the three-process diagnostic script on Windows. Preserve all output folders and logs. Compare v0.4.6 diagnostics with v0.4.5 only as an instrumented, one-factor diagnostic comparison; do not treat them as the uninstrumented cross-pattern benchmark.

## Required next validation stages

1. Run `dotnet build .\PatternComparison.sln -c Release`.
2. Run `dotnet run -c Release --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj` and preserve the complete 5/5 output.
3. Run `scripts\Run-Independent-Mvvm-Update-Diagnostics.ps1` with three independent launches, 30 samples, five warm-ups, and 10,000 tasks.
4. Verify 90 measured samples, one `CollectionChanged` notification per Update, no validation failures, and Release metadata.
5. If functional checks and diagnostics pass, rerun the uninstrumented WPF UI benchmark for MVC, MVP, and MVVM under the same v0.4.3 protocol and three independent processes.

All WPF timings remain programmatic action-to-Dispatcher-ApplicationIdle measurements, not physical display paint or mouse-to-photon latency.

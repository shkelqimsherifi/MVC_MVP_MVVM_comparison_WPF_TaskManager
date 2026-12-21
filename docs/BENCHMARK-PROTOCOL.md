# Benchmark protocol — presentation-logic harness v0.3

## Purpose

Compare the implemented MVC Controller, MVP Passive View Presenter, and MVVM ViewModel interaction paths under matched task-management workloads. This is a controlled micro/logic-path experiment, not a measurement of complete WPF user-perceived performance.

## Corrections in v0.3

- The repository is reset to the exact initial seed before every warm-up and measured sample. Add does not accumulate tasks across samples.
- Update and Complete select a valid task from the reset state before timing.
- Every measured operation is checked after timing. The run aborts if Add, Update, Complete, or Filter did not produce the expected state.
- MVC and MVP fake Views materialize the received task list with `ToArray()`, matching the corresponding WPF View methods. Their editor and feedback methods also update simple in-memory view state.
- MVVM uses the existing ViewModel commands, property setters, `ObservableCollection`, and refresh behavior.
- Input and selection preparation, repository reset, and post-operation validation are outside the timed interval.
- Pattern execution order rotates across measured samples and independent runs.
- The output includes a summary per pattern/operation/dataset/run and a second CSV containing every measured sample's latency and allocated bytes.

## Run command

From the solution root on Windows, after confirming the .NET 10 SDK is installed:

```powershell
dotnet run -c Release --project .\benchmarks\PatternComparison.Benchmarks\PatternComparison.Benchmarks.csproj -- --runs 5 --iterations 500 --warmup 100 --sizes 3,100,1000,10000 --output artifacts\benchmark-results-v0.3.csv
```

Outputs:

- `artifacts\benchmark-results-v0.3.csv` — per-run summary rows.
- `artifacts\benchmark-results-v0.3.samples.csv` — raw measured sample rows.

Use at least five independent runs where feasible. Keep the exact command, both CSV files, source archive checksum, and environment details. Do not edit raw output files.

## Timed interval

The timed region begins immediately before the synchronous controller event / presenter event / ViewModel command or filter-property change and ends when that call returns. It includes the corresponding application-service/repository operation and presentation-state refresh work invoked synchronously by that path.

It excludes:

- repository reset and initial seed creation;
- selection and input preparation;
- post-operation correctness validation;
- WPF control event dispatch, actual control binding/rendering, Dispatcher scheduling, layout, and paint;
- process startup and application initialization.

For MVC/MVP, the fake View's list-update method performs `ToArray()`, as does the actual WPF View method. This does not reproduce the full WPF ItemsControl pipeline. For MVVM, `ObservableCollection` clear/add notifications are part of the ViewModel refresh path. This is the actual implemented presentation mechanism, but it is not the same as measuring WPF rendering.

## Workload equivalence and caveats

Each pattern receives the same deterministic seed values and dataset size. The harness resets state before each operation, and each measured operation is required to succeed. Add uses the same title/notes, Update uses the same title/notes and a valid selected task, Complete selects an active task, and Filter changes from All to Active.

The common application service and repository are included in all three timings. The benchmark therefore measures these specific presentation paths plus their shared service work; it does not isolate pure controller/presenter/ViewModel instruction cost. The repository used by the harness is a package-free resettable in-memory implementation of the same `ITaskRepository` contract. It avoids lock contention and does not represent a database or concurrent workload.

MVC/MVP fake Views model the relevant interface update calls and list materialization but do not instantiate WPF controls. The benchmark cannot support claims about actual WPF rendering performance, UI responsiveness, CPU usage, startup, process memory, or executable size.

## Metrics

- Mean, median, p95, and population standard deviation of per-sample elapsed milliseconds, summarized separately for each run.
- Current-thread allocated bytes during the timed call, averaged per operation.
- Approximate operations per second, calculated as 1000 / mean milliseconds. This is a derived rate for this synchronous path, not a UI throughput measure.
- Per-sample latency and allocated-byte observations in the companion samples CSV.
- Runtime, OS description, process architecture, processor count, build configuration, machine name, and run timestamp in the CSV output.

Record CPU model, installed RAM, Windows edition/build, power mode, .NET SDK version (`dotnet --info`), and archive/source checksum separately in the experiment log. Use the same machine, power mode, Release build, and runtime for all runs. Close unrelated heavy applications and do not run under a debugger.

## Interpretation rules

- Do not treat the fastest median in one run as a universal winner.
- Compare distributions across independent runs; report medians and variability.
- Preserve failed runs and explain deviations; do not silently discard inconvenient results.
- Do not combine unlike metrics into an arbitrary composite score.
- Keep these presentation-logic measurements separate from future WPF UI latency and isolated process-memory measurements.
- The first v0.2 benchmark CSV is pilot data only and is not directly comparable with v0.3 because the harness methodology changed.

## Validation status

The v0.3 source has been reviewed statically. The authoring environment does not contain the .NET SDK, so compilation and execution have not been verified here. Run the solution build, logic checks, and benchmark on Windows before using any v0.3 results in the paper.

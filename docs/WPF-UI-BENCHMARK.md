# Actual WPF UI latency benchmark

## Purpose

This benchmark supplements (and must not be merged with) the console presentation-logic benchmark. It instantiates the production MVC, MVP Passive View, and MVVM WPF UserControls and exercises their actual Button click / ComboBox selection, controller/presenter event, ViewModel command/binding, DataGrid collection, and feedback update paths.

## Measurement boundary

- Start: immediately before the UI action is raised on the WPF UI thread.
- Add: button click after title/notes have been entered.
- Update: button click after selecting an active task and entering replacement values.
- Complete: button click after selecting an active task.
- Filter: changing the actual WPF filter ComboBox to Active.
- Stop: after the WPF Dispatcher reaches `ApplicationIdle`, allowing higher-priority binding, layout, render scheduling, and UI work to run.
- Excluded: application startup, window/control construction, initial data loading, selection/input preparation, and physical monitor scan-out. `ApplicationIdle` is not proof that a physical display frame has been painted.

Each sample uses a newly constructed UserControl and a newly seeded in-memory service. The same host Window is reused; setup and a Dispatcher idle wait occur before the timer starts. A validation check confirms that the operation succeeded. Pattern order rotates across sample groups.

## Run on Windows

From the solution root, in PowerShell:

```powershell
dotnet build .\PatternComparison.sln -c Release
dotnet run -c Release --project .\src\PatternComparison.Wpf\PatternComparison.Wpf.csproj -- --ui-benchmark --samples 30 --warmup 5 --sizes 3,100,1000,10000 --output artifacts\wpf-ui
```

If PowerShell blocks the script, this command does not require running a `.ps1` file.

The benchmark opens one WPF window and reuses it while replacing the active pattern view for each sample. Avoid interacting with the machine during the run. Keep the machine plugged in, use the same power mode, close background workloads, and record any interruptions.

## Outputs

- `wpf-ui-samples.csv`: one row per measured sample.
- `wpf-ui-summary.csv`: mean, median, p95, and standard deviation for each pattern / dataset / operation.
- `wpf-ui-environment.json`: OS, runtime, architecture, processor count, build configuration, sample counts, and measurement boundary.

With defaults, expected rows are 3 patterns × 4 operations × 4 dataset sizes × 30 samples = 1,440 raw observations and 48 summary rows. Five warm-up samples per scenario are excluded from output.

## Interpretation

These are synthetic, programmatically initiated WPF interactions on the UI thread, not human mouse-to-photon measurements. They capture application event/command processing and Dispatcher completion for the actual WPF controls. They do not measure physical display latency, startup, CPU utilization, or process memory. Report median and p95, retain raw observations, and avoid generalizing beyond this WPF implementation.

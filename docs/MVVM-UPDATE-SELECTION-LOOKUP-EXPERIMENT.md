# MVVM Update selection-lookup experiment — v0.4.6

## Question

Does the second selected-task lookup/assignment after `Refresh()` add measurable cost or contribute to the intermittent MVVM Update latency observed after the v0.4.5 bulk-reset change?

## Single controlled change

In v0.4.5, `UpdateTask()` calls the shared service and then `Refresh()`. `Refresh()` captures the currently selected task ID before replacing the bound collection and restores `SelectedTask` by finding that ID in the refreshed collection. The v0.4.5 `UpdateTask()` then performs a second `Tasks.FirstOrDefault(...)` lookup using the updated task ID and assigns `SelectedTask` again. Because the refreshed selection has already been restored, the second lookup/assignment is redundant.

v0.4.6 removes only that second lookup/assignment. The bulk-reset collection, service call, task order, filter behavior, commands, bindings, MVC/MVP implementations, and benchmark timing boundary remain unchanged.

## Correctness safeguards

The package-free MVVM check verifies that after Update: the same collection instance remains bound; exactly one collection Reset notification is emitted; the selected task ID is preserved; the selected title reflects the update; and `SelectedTask` is the exact refreshed DTO object contained in `Tasks`. It then continues through Complete and Completed filtering.

## Windows PowerShell execution

From the extracted solution root, first run the Release build and standalone checks:

```powershell
dotnet build .\PatternComparison.sln -c Release
dotnet run -c Release --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj
```

Then run three independent diagnostic processes:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Run-Independent-Mvvm-Update-Diagnostics.ps1" `
  -IndependentLaunches 3 `
  -Samples 30 `
  -Warmup 5 `
  -Size 10000
```

Expected output: 90 measured samples total, with each launch's environment JSON, sample CSV, and process log under `artifacts\mvvm-update-no-redundant-selection-independent`. Every sample must validate the updated task and should continue to report one `CollectionChanged` notification.

## Analysis protocol

Report per-process and pooled median, p95, mean, and standard deviation for `OuterActionToIdleMs`, `ViewModelUpdateTotalMs`, `CollectionReplaceMs`, and `SelectionRestoreMs`. Retain all samples, including high-latency observations. Compare v0.4.6 against v0.4.5 as an instrumented diagnostic experiment with the same three-process/30-sample/5-warm-up/10,000-task protocol. The `SelectionRestoreMs` stage in v0.4.6 now measures the selection restoration performed inside `Refresh()` only; v0.4.5's stage also included the redundant second lookup.

Do not add nested stage medians as if they were disjoint. The outer action-to-idle interval includes WPF work outside the ViewModel method. The diagnostic remains programmatic WPF action-to-Dispatcher-ApplicationIdle timing, not physical display paint or mouse-to-photon latency.

## Decision gate

If v0.4.6 reduces the typical or tail latency without changing functional behavior, retain the simpler path and proceed to the uninstrumented MVC/MVP/MVVM WPF benchmark rerun. If the 17/90-style high-latency subgroup persists, the redundant lookup is not an adequate explanation; the next investigation should instrument WPF DataGrid/binding behavior around the collection Reset and selection restoration rather than changing several factors at once.

Do not use instrumented v0.4.5/v0.4.6 measurements as the cross-pattern performance result or claim that an architectural pattern is inherently faster.

# MVVM Update stage diagnostic — v0.4.4 through v0.4.6

## Purpose

This diagnostic-only runner decomposes the MVVM Update path at the largest dataset (default 10,000 tasks). It was introduced in v0.4.4 to investigate the source-level hypothesis that clearing and repopulating the bound `ObservableCollection<TaskDto>` causes substantial WPF collection-change and binding work. Later controlled experiments changed the refresh mechanism and then removed a redundant selected-task lookup.

It does not replace or modify the v0.4.3 uninstrumented cross-pattern baseline. Instrumentation is enabled only by the dedicated diagnostic command and is intentionally excluded from the normal `--ui-benchmark` path.

## Run on Windows PowerShell

From the extracted solution root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Run-Independent-Mvvm-Update-Diagnostics.ps1" `
  -IndependentLaunches 3 `
  -Samples 30 `
  -Warmup 5 `
  -Size 10000
```

The helper builds Release once, then starts three independent WPF processes. Each process performs five warm-ups and records 30 measured Update samples using a fresh service, ViewModel, and WPF UserControl per sample. In v0.4.6, output is written under `artifacts\mvvm-update-no-redundant-selection-independent`.

## Recorded fields

- `OuterActionToIdleMs`: programmatic WPF button invocation through Dispatcher `ApplicationIdle`.
- `ServiceUpdateMs`: shared application-service update call.
- `GetTasksMs`: retrieval and DTO projection for the refreshed list.
- `CollectionClearMs` and `CollectionAddMs`: historical v0.4.4.1 fields for clearing and individually adding refreshed DTOs.
- `CollectionReplaceMs`: v0.4.5/v0.4.6 duration of `ResettableObservableCollection.ReplaceAll`.
- `SelectionRestoreMs`: in v0.4.4.1/v0.4.5, selection restoration inside `Refresh()` plus the redundant post-refresh lookup; in v0.4.6, only selection restoration inside `Refresh()` remains.
- `CommandStateNotificationsMs`: command-state notification calls during refresh.
- `ViewModelUpdateTotalMs`: complete ViewModel Update command duration, including feedback update.
- Notification counts: collection-change notifications, ViewModel property-change notifications, and command `CanExecuteChanged` notifications observed during the command.

The stage durations are nested/partially overlapping with the ViewModel total and must not be summed as if they were disjoint. The outer action-to-idle duration also includes WPF event/command routing and dispatcher work outside the ViewModel method.

## Output

Each process writes `mvvm-update-diagnostic-samples.csv`, `mvvm-update-diagnostic-environment.json`, and `process.log`. The v0.4.6 script stores the three independent folders under `artifacts\mvvm-update-no-redundant-selection-independent`.

## Interpretation limits

- These are diagnostic, instrumented measurements, not the uninstrumented v0.4.3 baseline values.
- Instrumentation and event counters add some overhead; use them to locate dominant stages, not to claim a new cross-pattern performance ranking.
- Collection-change counts indicate notification volume, not the cost of each notification in isolation.
- `Dispatcher.ApplicationIdle` does not prove physical display paint or mouse-to-photon latency.
- Compare v0.4.4.1, v0.4.5, and v0.4.6 as controlled diagnostic iterations, preserving all observations and documenting each code difference. Rerun all three patterns without diagnostic instrumentation before making comparative claims about an optimization.

# MVVM Update bulk-reset experiment — v0.4.5

## Purpose

This is a controlled optimization experiment following the v0.4.4.1 diagnostic. The only intended production-path change is how the MVVM ViewModel refreshes its existing bound task collection: instead of calling `Clear()` and adding every task individually, it uses `ResettableObservableCollection<T>.ReplaceAll` to mutate the same collection instance and issue one `NotifyCollectionChangedAction.Reset` notification.

Selection restoration, service calls, task ordering, filter behavior, commands, XAML bindings, and the MVC/MVP implementations remain unchanged. The resettable collection raises the expected `Count` and `Item[]` property notifications and one collection Reset event.

## Windows PowerShell execution

From the extracted solution root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File ".\scripts\Run-Independent-Mvvm-Update-Diagnostics.ps1" `
  -IndependentLaunches 3 `
  -Samples 30 `
  -Warmup 5 `
  -Size 10000
```

The script builds Release once and runs three independent processes. Each process performs five warm-ups and records 30 measured MVVM Update samples at 10,000 tasks. Output is written under `artifacts\mvvm-update-bulk-reset-independent`.

## Expected diagnostic differences

- `CollectionReplaceMs` measures the bulk replacement call.
- `CollectionChangedNotifications` should be exactly 1 per Update (one Reset), rather than 10,001 notifications (one Clear plus 10,000 Add events).
- `SelectionRestoreMs` remains separately measured and its implementation is intentionally unchanged.
- `OuterActionToIdleMs` and `ViewModelUpdateTotalMs` remain the key end-to-end diagnostic boundaries.

These are predictions, not results. Windows execution must verify the package builds, all operations validate, and notification counts match.

## Interpretation limits

- This is an instrumented diagnostic experiment, not the uninstrumented v0.4.3 cross-pattern benchmark.
- Do not compare its raw times directly with v0.4.3 or claim a cross-pattern performance improvement.
- The purpose is to test whether replacing per-item notifications reduces collection-refresh time and whether selection restoration remains a separate cost.
- `Dispatcher.ApplicationIdle` is not physical display paint or mouse-to-photon latency.
- If this experiment validates, run the uninstrumented WPF benchmark for MVC, MVP, and MVVM under the same v0.4.3 protocol before making a comparative claim.

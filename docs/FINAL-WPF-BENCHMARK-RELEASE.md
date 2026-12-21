# Final uninstrumented WPF comparative benchmark — v0.4.8

## Release composition

- **Application implementation:** v0.4.6 production behavior, including ResettableObservableCollection<T>.ReplaceAll and removal of the redundant post-refresh selected-task lookup.
- **Measurement implementation:** the uninstrumented WpfUiBenchmarkRunner.cs from v0.4.3. Its Git blob SHA is 1405e371ab5f4943021723dbc420f032c9ab8607 in both source versions.
- **Independent-process launcher:** Run-Independent-Wpf-UiBenchmarks.ps1, unchanged from v0.4.3 (Git blob SHA 8be610ec2076da4a753dea20ecd2b7e1aeff2331).
- **Excluded:** MVVM diagnostic runner and its separate launcher. Diagnostic runs from v0.4.4.1–v0.4.7.1 remain historical diagnostic evidence and must not be pooled with this cross-pattern dataset.
- **Scope:** WPF Add, Update, Complete, and Filter interactions; dataset sizes 3, 100, 1,000, and 10,000.

## Pre-run verification

Use the same Windows machine and .NET 10 runtime used for the previous WPF measurements. Close unrelated heavy workloads, connect AC power, retain the same Windows power mode, and avoid interacting with the desktop during a run.

From the solution root:

```powershell
dotnet --info
dotnet run -c Release --project .\tests\PatternComparison.Checks\PatternComparison.Checks.csproj
```

Require all five logic checks to pass. Then run the independent WPF benchmark script:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Run-Independent-Wpf-UiBenchmarks.ps1 -IndependentLaunches 3 -Samples 30 -Warmup 5 -Sizes "3,100,1000,10000"
```

The script builds the solution in Release once, then launches three separate WPF benchmark processes. Do not run the diagnostic script or use diagnostic instrumentation in these measurements.

## Expected sample counts

Per process:

- 3 patterns × 4 operations × 4 dataset sizes × 30 measured samples = **1,440 raw observations**.
- 3 × 4 × 4 = **48 summary rows**.
- Five warm-up samples per pattern/operation/size combination are excluded from the measured CSV.

Across three independent process launches:

- **4,320 raw observations**.
- **144 per-process summary rows** (48 per process).

The raw CSV, summary CSV, environment JSON, and process log are stored separately under artifacts/wpf-ui-independent/run-01 through run-03. Preserve the entire directory unchanged and commit or archive it with the source commit identifier.

## Measurement boundary

The timer begins immediately before the programmatically initiated WPF UI action and ends after the WPF Dispatcher reaches ApplicationIdle. It includes the production WPF control and pattern-specific event/command path, binding/collection work, and dispatcher processing within that boundary.

It excludes application startup, initial control construction, initial data loading, selection/input preparation, and physical monitor scan-out. It is **not** a mouse-to-photon or frame-paint measurement. Do not describe it as physical display latency.

## Analysis and reporting

1. Report each process run separately (median and p95 by pattern, operation, and dataset size).
2. Also report pooled 90-sample medians/p95 for each scenario, explicitly noting that observations are nested within three independent process launches.
3. Retain all observations, including long-tail samples. Do not trim outliers.
4. Report median and p95 as primary latency summaries; include mean and standard deviation only as supplementary descriptors.
5. Use the actual environment JSON and supplement missing context manually: CPU model, installed RAM, power mode, display resolution/refresh rate, Windows edition/build, .NET SDK/runtime, and commit SHA.
6. Record any interruptions, background load, thermal/power changes, or run failures.
7. Keep the v0.4.4.1–v0.4.7.1 diagnostic measurements separate. They answer a different, instrumented MVVM-only question.

## Evidence status

The v0.4.7.1 diagnostic source was reported by the user as building successfully and passing 5/5 package-free logic checks. The v0.4.8 clean comparative release has not yet been compiled or run after diagnostic code removal. Its own Windows build, 5/5 checks, and three benchmark launches are required before treating its outputs as final evidence.

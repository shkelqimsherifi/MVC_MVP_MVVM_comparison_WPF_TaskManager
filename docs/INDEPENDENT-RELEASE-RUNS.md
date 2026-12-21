# Independent Release benchmark repetitions

## Purpose

The current Release CSV contains five numbered run batches, but all batches share one timestamp. They were therefore collected within one benchmark invocation, not five independently launched processes. This procedure adds independent process-level repetitions without changing the existing workload or timed region.

## Procedure

1. Use the same Windows machine and the exact v0.3 source tree used for the current Release dataset.
2. Connect the machine to AC power, select the same Windows power mode used for all repetitions, close unrelated CPU/memory-intensive applications, and do not run under a debugger.
3. Open PowerShell in the solution root.
4. Run:

   ```powershell
   .\scripts\Run-Independent-ReleaseBenchmarks.ps1 -IndependentLaunches 5 -Iterations 500 -Warmup 100 -Sizes "3,100,1000,10000"
   ```

   Optionally pass `-SourceArchivePath .\mvc-mvp-mvvm-csharp-v0.3-benchmark-corrected.zip` if that archive is present locally; the script records its SHA-256 checksum.
5. The script captures OS/build, CPU model/core counts, installed RAM, active power scheme, and `dotnet --info`; builds the benchmark once; then launches five separate `dotnet` processes. Build time is not part of the benchmark.
6. It saves one summary CSV, one raw-sample CSV, and one log per process launch, then packages all evidence into `artifacts\independent-release-results.zip`.

## Order balancing

The benchmark accepts `--order-offset` (0, 1, or 2) so successive independent processes begin with different pattern-order offsets. The within-run order continues to rotate across samples. The script cycles offsets 0, 1, 2, 0, 1 for five launches.

## Expected output

For each independent process, with the default four sizes, four operations, three patterns, and 500 samples per scenario:

- 48 summary rows (1 run × 4 sizes × 4 operations × 3 patterns).
- 24,000 raw sample rows (48 scenarios × 500 samples).

Across five process launches:

- 240 summary rows total.
- 120,000 raw sample rows total.

Each launch's summary and sample files must agree on run, pattern, size, operation, and sample count. Each CSV should identify `Release` as its build configuration. The five process timestamps should differ.

## Interpretation

These remain presentation-logic measurements from the console harness. Independent processes improve the independence of repetitions but do not turn the results into WPF UI latency. Do not mix these CSVs with the existing same-process five-batch dataset; report the independent-process results as a separate repetition set. Preserve all raw files and logs.

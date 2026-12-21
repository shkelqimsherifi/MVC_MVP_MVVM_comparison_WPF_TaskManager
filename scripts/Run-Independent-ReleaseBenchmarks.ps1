[CmdletBinding()]
param(
    [int]$IndependentLaunches = 5,
    [int]$Iterations = 500,
    [int]$Warmup = 100,
    [string]$Sizes = '3,100,1000,10000',
    [string]$SourceArchivePath = ''
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$benchmarkProject = Join-Path $root 'benchmarks\PatternComparison.Benchmarks\PatternComparison.Benchmarks.csproj'
$benchmarkDll = Join-Path $root 'benchmarks\PatternComparison.Benchmarks\bin\Release\net10.0\PatternComparison.Benchmarks.dll'
$outDir = Join-Path $root 'artifacts\independent-release'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

if ($IndependentLaunches -lt 3) { throw 'Use at least 3 independent process launches; 5 is recommended.' }
if ($Iterations -lt 30) { throw 'Use at least 30 measured iterations per scenario.' }

# Capture the machine/runtime context before building or measuring.
$os = Get-CimInstance Win32_OperatingSystem
$cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
$computer = Get-CimInstance Win32_ComputerSystem
$power = (powercfg /getactivescheme 2>&1 | Out-String).Trim()
$metadata = @(
    "CapturedLocal: $(Get-Date -Format o)"
    "CapturedUtc: $([DateTime]::UtcNow.ToString('o'))"
    "ComputerName: $env:COMPUTERNAME"
    "OSCaption: $($os.Caption)"
    "OSVersion: $($os.Version)"
    "OSBuildNumber: $($os.BuildNumber)"
    "WindowsDisplayVersion: $((Get-ItemProperty 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion' -ErrorAction SilentlyContinue).DisplayVersion)"
    "CPUName: $($cpu.Name)"
    "CPUCores: $($cpu.NumberOfCores)"
    "CPULogicalProcessors: $($cpu.NumberOfLogicalProcessors)"
    "InstalledRAM_GiB: $([math]::Round($computer.TotalPhysicalMemory / 1GB, 2))"
    "ActivePowerScheme: $power"
    "IndependentLaunches: $IndependentLaunches"
    "IterationsPerScenario: $Iterations"
    "WarmupPerScenario: $Warmup"
    "DatasetSizes: $Sizes"
)
$metadata | Set-Content -Encoding UTF8 (Join-Path $outDir 'environment.txt')
dotnet --info 2>&1 | Out-File -Encoding UTF8 (Join-Path $outDir 'dotnet-info.txt')

if ($SourceArchivePath -and (Test-Path $SourceArchivePath)) {
    Get-FileHash -Algorithm SHA256 -Path $SourceArchivePath |
        Format-List | Out-File -Encoding UTF8 (Join-Path $outDir 'source-archive-sha256.txt')
}

Write-Host 'Building Release benchmark once (build time is excluded from measured runs)...' -ForegroundColor Cyan
& dotnet build $benchmarkProject -c Release --nologo 2>&1 |
    Tee-Object -FilePath (Join-Path $outDir 'build.log')
if ($LASTEXITCODE -ne 0) { throw "Release build failed with exit code $LASTEXITCODE. See artifacts\independent-release\build.log" }
if (-not (Test-Path $benchmarkDll)) { throw "Benchmark DLL not found: $benchmarkDll" }

for ($i = 1; $i -le $IndependentLaunches; $i++) {
    $runName = 'launch-{0:D2}' -f $i
    $summary = Join-Path $outDir "$runName.csv"
    $log = Join-Path $outDir "$runName.log"
    $orderOffset = ($i - 1) % 3

    Write-Host "Starting independent process $i/$IndependentLaunches (order offset $orderOffset)..." -ForegroundColor Cyan
    & dotnet $benchmarkDll `
        --runs 1 `
        --iterations $Iterations `
        --warmup $Warmup `
        --sizes $Sizes `
        --order-offset $orderOffset `
        --output $summary 2>&1 | Tee-Object -FilePath $log

    if ($LASTEXITCODE -ne 0) { throw "Benchmark process $i failed with exit code $LASTEXITCODE. See $log" }
    if (-not (Test-Path $summary)) { throw "Expected summary CSV was not created: $summary" }
    $samples = [IO.Path]::Combine($outDir, "$runName.samples.csv")
    if (-not (Test-Path $samples)) { throw "Expected raw sample CSV was not created: $samples" }
}

@'
Run completed. Preserve this entire folder unchanged as raw evidence.
Each launch-XX pair was produced by a separate dotnet process invocation.
Do not merge or edit the CSVs before archiving them.
'@ | Set-Content -Encoding UTF8 (Join-Path $outDir 'README.txt')

$zipPath = Join-Path $root 'artifacts\independent-release-results.zip'
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }
Compress-Archive -Path (Join-Path $outDir '*') -DestinationPath $zipPath -CompressionLevel Optimal
Write-Host "Completed. Results archive: $zipPath" -ForegroundColor Green

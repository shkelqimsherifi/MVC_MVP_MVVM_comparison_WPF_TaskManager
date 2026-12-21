[CmdletBinding()]
param(
    [int]$IndependentLaunches = 3,
    [int]$Samples = 30,
    [int]$Warmup = 5,
    [string]$Sizes = "3,100,1000,10000",
    [string]$OutputDirectory = "artifacts\wpf-ui-independent"
)

$ErrorActionPreference = "Stop"
$solutionRoot = Split-Path -Parent $PSScriptRoot
Set-Location $solutionRoot

if ($IndependentLaunches -lt 1) { throw "IndependentLaunches must be at least 1." }
if ($Samples -lt 1) { throw "Samples must be at least 1." }
if ($Warmup -lt 0) { throw "Warmup cannot be negative." }

$project = ".\src\PatternComparison.Wpf\PatternComparison.Wpf.csproj"
$appDll = ".\src\PatternComparison.Wpf\bin\Release\net10.0-windows\PatternComparison.Wpf.dll"
$rootOutput = Join-Path $solutionRoot $OutputDirectory
New-Item -ItemType Directory -Force -Path $rootOutput | Out-Null

Write-Host "Building WPF application in Release mode..."
dotnet build .\PatternComparison.sln -c Release
if ($LASTEXITCODE -ne 0) { throw "Release build failed." }
if (-not (Test-Path $appDll)) { throw "Expected WPF assembly not found: $appDll" }

for ($launch = 1; $launch -le $IndependentLaunches; $launch++) {
    $runName = "run-{0:D2}" -f $launch
    $runOutput = Join-Path $rootOutput $runName
    New-Item -ItemType Directory -Force -Path $runOutput | Out-Null
    $logPath = Join-Path $runOutput "process.log"

    Write-Host "Starting independent WPF UI benchmark $launch/$IndependentLaunches..."
    & dotnet $appDll --ui-benchmark --samples $Samples --warmup $Warmup --sizes $Sizes --output $runOutput *>&1 |
        Tee-Object -FilePath $logPath
    if ($LASTEXITCODE -ne 0) { throw "WPF UI benchmark launch $launch failed. See $logPath" }
}

Write-Host "All independent WPF UI benchmark launches completed. Results: $rootOutput"

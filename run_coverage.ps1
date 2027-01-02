$ErrorActionPreference = 'Stop'

$ScriptDir = $PSScriptRoot

$configPath = Join-Path $ScriptDir "ExtremeRoles.UnitTest\coverage.config"
$unitTestProjPath = Join-Path $ScriptDir "ExtremeRoles.UnitTest\ExtremeRoles.UnitTest.csproj"
$debugApiTestProjPath = Join-Path $ScriptDir "ExtremeRoles.DebugApi.UnitTest\ExtremeRoles.DebugApi.UnitTest.csproj"

$extraArgs = @($args)
if ($extraArgs.Count -gt 0 -and [string]$extraArgs[0] -eq '--') {
    $extraArgs = @($extraArgs | Select-Object -Skip 1)
}

$hasDebugApiFilter = ($extraArgs | Where-Object { [string]$_ -like '*ExtremeRoles.DebugApi.UnitTest*' }).Count -gt 0

if ($hasDebugApiFilter) {
    Write-Host "=== Running DebugApi Unit Tests with Coverage ==="
    $debugApiArgs = @(
        "test",
        "--project", $debugApiTestProjPath,
        "--",
        "--coverage",
        "--coverage-output-format", "cobertura",
        "--coverage-output", "debugapi.coverage.cobertura.xml"
    ) + $extraArgs

    & dotnet $debugApiArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
elseif ($extraArgs.Count -eq 0) {
    Write-Host "=== Building ExtremeRoles with Mock ==="
    & (Join-Path $ScriptDir "ExtremeRoles.UnitTest\build_with_mock.ps1")

    Write-Host "=== Running Unit Tests with Coverage ==="
    $unitTestArgs = @(
        "test",
        "--project", $unitTestProjPath,
        "--",
        "--coverage",
        "--coverage-output-format", "cobertura",
        "--coverage-output", "coverage.cobertura.xml",
        "--coverage-settings", $configPath
    )

    & dotnet $unitTestArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    Write-Host "=== Running DebugApi Unit Tests with Coverage ==="
    $debugApiArgs = @(
        "test",
        "--project", $debugApiTestProjPath,
        "--",
        "--coverage",
        "--coverage-output-format", "cobertura",
        "--coverage-output", "debugapi.coverage.cobertura.xml"
    )

    & dotnet $debugApiArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
else {
    Write-Host "=== Building ExtremeRoles with Mock ==="
    & (Join-Path $ScriptDir "ExtremeRoles.UnitTest\build_with_mock.ps1")

    Write-Host "=== Running Unit Tests with Coverage ==="
    $unitTestArgs = @(
        "test",
        "--project", $unitTestProjPath,
        "--",
        "--coverage",
        "--coverage-output-format", "cobertura",
        "--coverage-output", "coverage.cobertura.xml",
        "--coverage-settings", $configPath
    ) + $extraArgs

    & dotnet $unitTestArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

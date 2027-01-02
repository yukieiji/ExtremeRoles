$ErrorActionPreference = 'Stop'

$ScriptDir = $PSScriptRoot
$AllowedLogLevels = @('Debug', 'Info', 'Warning', 'Error', 'None')
$LogLevel = 'None'
$TestArgs = @()

for ($i = 0; $i -lt $args.Count; $i++) {
    $arg = [string]$args[$i]
    if ($arg -eq '--') {
        for ($j = $i; $j -lt $args.Count; $j++) {
            $TestArgs += $args[$j]
        }
        break
    }

    if ($arg -in @('-LogLevel', '-l', '--log-level', '--loglevel')) {
        if ($i + 1 -ge $args.Count) {
            Write-Error "$arg requires a log level value ($($AllowedLogLevels -join ', '))."
            exit 1
        }
        $LogLevel = [string]$args[$i + 1]
        $i++
        continue
    }

    if ($arg -match '^(--log-level|--loglevel|-LogLevel)=(.*)$') {
        $LogLevel = $Matches[2]
        continue
    }

    $TestArgs += $args[$i]
}

if ($LogLevel -notin $AllowedLogLevels) {
    Write-Error "Invalid log level '$LogLevel'. Allowed values: $($AllowedLogLevels -join ', ')."
    exit 1
}

$unitTestProjPath = Join-Path $ScriptDir "ExtremeRoles.UnitTest\ExtremeRoles.UnitTest.csproj"
$debugApiTestProjPath = Join-Path $ScriptDir "ExtremeRoles.DebugApi.UnitTest\ExtremeRoles.DebugApi.UnitTest.csproj"
$hasDebugApiFilter = ($TestArgs | Where-Object { [string]$_ -like '*ExtremeRoles.DebugApi.UnitTest*' }).Count -gt 0

if ($hasDebugApiFilter) {
    Write-Host "=== Running DebugApi Unit Tests ==="
    & dotnet test --project $debugApiTestProjPath @TestArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
elseif ($TestArgs.Count -eq 0) {
    Write-Host "=== Building ExtremeRoles with Mock ==="
    & (Join-Path $ScriptDir "ExtremeRoles.UnitTest\build_with_mock.ps1") -LogLevel $LogLevel
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    Write-Host "=== Running Unit Tests ==="
    & dotnet test --project $unitTestProjPath
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    Write-Host "=== Running DebugApi Unit Tests ==="
    & dotnet test --project $debugApiTestProjPath
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
else {
    Write-Host "=== Building ExtremeRoles with Mock ==="
    & (Join-Path $ScriptDir "ExtremeRoles.UnitTest\build_with_mock.ps1") -LogLevel $LogLevel
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }

    Write-Host "=== Running Unit Tests ==="
    & dotnet test --project $unitTestProjPath @TestArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

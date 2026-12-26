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

Write-Host "=== Building ExtremeRoles with Mock ==="
& (Join-Path $ScriptDir "ExtremeRoles.UnitTest\build_with_mock.ps1") -LogLevel $LogLevel
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "=== Running Unit Tests ==="
$projPath = Join-Path $ScriptDir "ExtremeRoles.UnitTest\ExtremeRoles.UnitTest.csproj"
& dotnet test --project $projPath @TestArgs
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

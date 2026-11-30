[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ConnectionString = $env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw 'Set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING or pass -ConnectionString.'
}

$connection = [System.Data.Common.DbConnectionStringBuilder]::new()
$connection.ConnectionString = $ConnectionString
foreach ($requiredKey in @('Host', 'Database', 'Username')) {
    if (-not $connection.ContainsKey($requiredKey) -or [string]::IsNullOrWhiteSpace([string]$connection[$requiredKey])) {
        throw "The test connection string must include $requiredKey."
    }
}

$databaseName = [string]$connection['Database']
if ($databaseName -notmatch '(?i)_test$') {
    throw 'Refusing to reset a database whose name does not end with _test.'
}

$psql = Get-Command psql -ErrorAction Stop
$environmentNames = @('PGHOST', 'PGPORT', 'PGDATABASE', 'PGUSER', 'PGPASSWORD', 'PGSSLMODE')
$previousEnvironment = @{}
foreach ($name in $environmentNames) {
    $previousEnvironment[$name] = [Environment]::GetEnvironmentVariable($name, 'Process')
}

try {
    $env:PGHOST = [string]$connection['Host']
    $env:PGPORT = if ($connection.ContainsKey('Port')) { [string]$connection['Port'] } else { '5432' }
    $env:PGDATABASE = $databaseName
    $env:PGUSER = [string]$connection['Username']
    if ($connection.ContainsKey('Password')) {
        $env:PGPASSWORD = [string]$connection['Password']
    }
    else {
        Remove-Item -LiteralPath Env:PGPASSWORD -ErrorAction SilentlyContinue
    }
    if ($connection.ContainsKey('SSL Mode')) {
        $env:PGSSLMODE = ([string]$connection['SSL Mode']).ToLowerInvariant()
    }
    else {
        Remove-Item -LiteralPath Env:PGSSLMODE -ErrorAction SilentlyContinue
    }

    if ($PSCmdlet.ShouldProcess($databaseName, 'truncate and reload the legacy relative-date dataset')) {
        $sqlFile = Join-Path $PSScriptRoot 'relative-date-test-dataset.sql'
        & $psql.Source --no-psqlrc --set=ON_ERROR_STOP=1 --file $sqlFile
        if ($LASTEXITCODE -ne 0) {
            throw "psql failed while resetting the disposable test database (exit code $LASTEXITCODE)."
        }
    }
}
finally {
    foreach ($name in $environmentNames) {
        $previousValue = $previousEnvironment[$name]
        if ([string]::IsNullOrEmpty($previousValue)) {
            Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue
        }
        else {
            [Environment]::SetEnvironmentVariable($name, $previousValue, 'Process')
        }
    }
}

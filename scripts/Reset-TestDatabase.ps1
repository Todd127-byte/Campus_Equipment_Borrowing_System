[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [string] $ConnectionString = $env:EQUIPMENT_BORROWING_TEST_CONNECTION_STRING,
    [string] $PsqlPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw 'Set EQUIPMENT_BORROWING_TEST_CONNECTION_STRING or pass -ConnectionString.'
}

$connection = [System.Data.Common.DbConnectionStringBuilder]::new()
$connection.set_ConnectionString($ConnectionString)
foreach ($requiredKey in @('Host', 'Database', 'Username')) {
    if (-not $connection.ContainsKey($requiredKey) -or [string]::IsNullOrWhiteSpace([string]$connection[$requiredKey])) {
        throw "The test connection string must include $requiredKey."
    }
}

$databaseName = [string]$connection['Database']
if ($databaseName -notmatch '(?i)_test$') {
    throw 'Refusing to reset a database whose name does not end with _test.'
}

if ([string]::IsNullOrWhiteSpace($PsqlPath)) {
    $psqlCommand = Get-Command psql -ErrorAction SilentlyContinue
    if ($psqlCommand) {
        $PsqlPath = $psqlCommand.Source
    }
    else {
        $candidate = Join-Path $env:ProgramFiles 'PostgreSQL\18\bin\psql.exe'
        if (Test-Path -LiteralPath $candidate) {
            $PsqlPath = $candidate
        }
        else {
            throw 'psql was not found. Pass -PsqlPath or add psql to PATH.'
        }
    }
}

if (-not (Test-Path -LiteralPath $PsqlPath)) {
    throw "psql was not found at '$PsqlPath'."
}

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

    if ($PSCmdlet.ShouldProcess($databaseName, 'truncate and reload the controlled acceptance dataset')) {
        $sqlFile = Join-Path $PSScriptRoot 'fixed-date-test-dataset.sql'
        & $PsqlPath --no-psqlrc --set=ON_ERROR_STOP=1 --file $sqlFile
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

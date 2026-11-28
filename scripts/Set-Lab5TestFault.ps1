[CmdletBinding(SupportsShouldProcess = $true, ConfirmImpact = 'High')]
param(
    [Parameter(Mandatory)]
    [ValidateSet('Install', 'Remove')]
    [string] $Action,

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
    throw 'Refusing to change a database whose name does not end with _test.'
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
    $env:PGPASSWORD = if ($connection.ContainsKey('Password')) { [string]$connection['Password'] } else { '' }
    if ($connection.ContainsKey('SSL Mode')) {
        $env:PGSSLMODE = ([string]$connection['SSL Mode']).ToLowerInvariant()
    }

    if ($PSCmdlet.ShouldProcess($databaseName, "$Action the Lab 5 checkout fault trigger")) {
        $sqlName = if ($Action -eq 'Install') { 'install-lab5-checkout-fault.sql' } else { 'remove-lab5-checkout-fault.sql' }
        $sqlFile = Join-Path $PSScriptRoot $sqlName
        & $psql.Source --no-psqlrc --set=ON_ERROR_STOP=1 --file $sqlFile
        if ($LASTEXITCODE -ne 0) {
            throw "psql failed while applying the test fault action (exit code $LASTEXITCODE)."
        }
    }
}
finally {
    foreach ($name in $environmentNames) {
        [Environment]::SetEnvironmentVariable($name, $previousEnvironment[$name], 'Process')
    }
}

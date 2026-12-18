param(
    [string]$HostName = "127.0.0.1",
    [int]$Port = 5432,
    [string]$Database = "clinica_veterinaria_huellas",
    [string]$Username = "postgres",
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "backups")
)

$pgDump = Get-Command pg_dump -ErrorAction Stop
$version = & $pgDump.Source --version
if ($LASTEXITCODE -ne 0 -or $version -notmatch '^pg_dump \(PostgreSQL\) 17\.') {
    throw "Se requiere pg_dump de PostgreSQL 17. Versión encontrada: $version"
}

if (-not (Test-Path -LiteralPath $OutputDirectory)) {
    New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
}

$timestamp = Get-Date -Format "yyyyMMdd-HHmmss"
$outputPath = Join-Path $OutputDirectory "clinica-veterinaria-$timestamp.sql"

& $pgDump.Source `
    --host $HostName `
    --port $Port `
    --username $Username `
    --dbname $Database `
    --format=plain `
    --no-owner `
    --no-acl `
    --file $outputPath

if ($LASTEXITCODE -ne 0) {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath
    }
    throw "pg_dump finalizó con código $LASTEXITCODE."
}

Write-Output "Respaldo creado: $outputPath"

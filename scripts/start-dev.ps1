
$ErrorActionPreference = 'Stop'

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$ComposeFile = Join-Path $ProjectRoot 'docker-compose.yml'
$OverrideFile = Join-Path $ProjectRoot 'docker-compose.override.yml'
$EnvFile = Join-Path $ProjectRoot '.env'

if (-not (Get-Command docker -ErrorAction SilentlyContinue)) {
    throw 'Docker CLI was not found. Install Docker Desktop and ensure it is available in PATH.'
}

foreach ($File in @($ComposeFile, $EnvFile)) {
    if (-not (Test-Path $File)) {
        throw "Required file not found: $File"
    }
}

$ComposeArgs = @(
    '--project-directory', $ProjectRoot,
    '--env-file', $EnvFile,
    '-f', $ComposeFile
)

if ((Test-Path $OverrideFile) -and
    -not [string]::IsNullOrWhiteSpace((Get-Content $OverrideFile -Raw))) {
    $ComposeArgs += @('-f', $OverrideFile)
}

$ComposeArgs += @('up', '-d', '--build')

Write-Host 'Starting development environment...' -ForegroundColor Cyan

& docker compose @ComposeArgs

if ($LASTEXITCODE -ne 0) {
    throw 'Failed to start the development environment.'
}

Write-Host 'Development environment started successfully.' -ForegroundColor Green

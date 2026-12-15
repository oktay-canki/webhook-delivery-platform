# scripts/verify.ps1

param(
    [string]$SolutionPath
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$failures = [System.Collections.Generic.List[string]]::new()

if (-not $SolutionPath) {
    $solutions = @(
        Get-ChildItem -Path $repoRoot -File |
            Where-Object { $_.Extension -in ".sln", ".slnx" }
    )

    if ($solutions.Count -ne 1) {
        throw "Expected exactly one solution file in the repository root. Specify -SolutionPath explicitly."
    }

    $SolutionPath = $solutions[0].FullName
}
elseif (-not [System.IO.Path]::IsPathRooted($SolutionPath)) {
    $SolutionPath = Join-Path $repoRoot $SolutionPath
}

if (-not (Test-Path -LiteralPath $SolutionPath -PathType Leaf)) {
    throw "Solution file not found: $SolutionPath"
}

function Invoke-Verification {
    param(
        [string]$Name,
        [string[]]$Arguments
    )

    Write-Host "`n========================================" -ForegroundColor Cyan
    Write-Host " $Name" -ForegroundColor Cyan
    Write-Host "========================================`n" -ForegroundColor Cyan

    & dotnet @Arguments

    if ($LASTEXITCODE -ne 0) {
        $script:failures.Add($Name)
        Write-Host "`nFAILED: $Name" -ForegroundColor Red
    }
    else {
        Write-Host "`nPASSED: $Name" -ForegroundColor Green
    }
}

Push-Location $repoRoot

try {
    Invoke-Verification "Tests" @(
        "test",
        $SolutionPath
    )

    Invoke-Verification "Build" @(
        "build",
        $SolutionPath
    )

    Invoke-Verification "Format" @(
        "format",
        $SolutionPath,
        "--verify-no-changes"
    )
}
finally {
    Pop-Location
}

Write-Host "`n========================================" -ForegroundColor Cyan
Write-Host " Verification Summary" -ForegroundColor Cyan
Write-Host "========================================`n" -ForegroundColor Cyan

if ($failures.Count -gt 0) {
    Write-Host "Failed checks:" -ForegroundColor Red

    foreach ($failure in $failures) {
        Write-Host " - $failure" -ForegroundColor Red
    }

    exit 1
}

Write-Host "All verification checks passed." -ForegroundColor Green
exit 0
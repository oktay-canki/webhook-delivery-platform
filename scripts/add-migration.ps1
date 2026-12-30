param(
    [Parameter(Mandatory = $true)]
    [string]$Name
)

$ErrorActionPreference = "Stop"

$migrationsPath = "src/WebhookDeliveryPlatform.Core/Infrastructure/Persistence/Migrations"

dotnet ef migrations add $Name `
    --project src/WebhookDeliveryPlatform.Core `
    --startup-project src/WebhookDeliveryPlatform.Api `
    --context AppDbContext `
    --output-dir Infrastructure/Persistence/Migrations

if ($LASTEXITCODE -ne 0) {
    throw "Failed to create migration '$Name'."
}

Get-ChildItem $migrationsPath -Filter "*.cs" -File | ForEach-Object {
    $content = [System.IO.File]::ReadAllText($_.FullName)

    [System.IO.File]::WriteAllText(
        $_.FullName,
        $content,
        [System.Text.UTF8Encoding]::new($false)
    )
}

Write-Host "Migration '$Name' created successfully."

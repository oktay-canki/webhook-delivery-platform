
$ErrorActionPreference = "Stop"

dotnet ef migrations remove `
    --project src/WebhookDeliveryPlatform.Core `
    --startup-project src/WebhookDeliveryPlatform.Api `
    --context AppDbContext

if ($LASTEXITCODE -ne 0) {
    throw "Failed to remove the last migration."
}

Write-Host "Last migration removed successfully."


$ErrorActionPreference = "Stop"

dotnet ef database update `
    --project src/WebhookDeliveryPlatform.Core `
    --startup-project src/WebhookDeliveryPlatform.Api `
    --context AppDbContext

if ($LASTEXITCODE -ne 0) {
    throw "Failed to apply database migrations."
}
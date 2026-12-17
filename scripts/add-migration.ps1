param(
    [Parameter(Mandatory = $true)]
    [string]$Name
)

dotnet ef migrations add $Name `
    --project src/WebhookDeliveryPlatform.Core `
    --startup-project src/WebhookDeliveryPlatform.Api `
    --context AppDbContext `
    --output-dir Infrastructure/Persistence/Migrations

if ($LASTEXITCODE -ne 0) {
    throw "Failed to create migration '$Name'."
}
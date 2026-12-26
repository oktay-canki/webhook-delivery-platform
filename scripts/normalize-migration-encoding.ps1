$migrationsPath = "src/WebhookDeliveryPlatform.Core/Infrastructure/Persistence/Migrations"

Get-ChildItem $migrationsPath -Filter "*.cs" -File | ForEach-Object {
    $content = [System.IO.File]::ReadAllText($_.FullName)

    [System.IO.File]::WriteAllText(
        $_.FullName,
        $content,
        [System.Text.UTF8Encoding]::new($false)
    )
}
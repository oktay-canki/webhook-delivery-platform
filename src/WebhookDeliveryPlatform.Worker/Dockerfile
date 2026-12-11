
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy shared build configuration
COPY Directory.Build.props ./
COPY Directory.Packages.props ./

# Copy project files for dependency restoration
COPY src/WebhookDeliveryPlatform.Worker/WebhookDeliveryPlatform.Worker.csproj src/WebhookDeliveryPlatform.Worker/
COPY src/WebhookDeliveryPlatform.Core/WebhookDeliveryPlatform.Core.csproj src/WebhookDeliveryPlatform.Core/

# Restore dependencies
RUN dotnet restore src/WebhookDeliveryPlatform.Worker/WebhookDeliveryPlatform.Worker.csproj

# Copy source code
COPY src/ src/

# Publish application
RUN dotnet publish src/WebhookDeliveryPlatform.Worker/WebhookDeliveryPlatform.Worker.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "WebhookDeliveryPlatform.Worker.dll"]

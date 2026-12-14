
# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy shared build configuration
COPY Directory.Build.props ./
COPY Directory.Packages.props ./

# Copy project files for dependency restoration
COPY src/WebhookDeliveryPlatform.Api/WebhookDeliveryPlatform.Api.csproj src/WebhookDeliveryPlatform.Api/
COPY src/WebhookDeliveryPlatform.Core/WebhookDeliveryPlatform.Core.csproj src/WebhookDeliveryPlatform.Core/

# Restore dependencies
RUN dotnet restore src/WebhookDeliveryPlatform.Api/WebhookDeliveryPlatform.Api.csproj

# Copy source code
COPY src/ src/

# Publish application
RUN dotnet publish src/WebhookDeliveryPlatform.Api/WebhookDeliveryPlatform.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        libgssapi-krb5-2 \
        curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "WebhookDeliveryPlatform.Api.dll"]

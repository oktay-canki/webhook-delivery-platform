# Endpoints Module

Manages webhook destination URLs for authenticated accounts: registration, configuration, lifecycle, destination validation, signing secrets. Endpoints must satisfy business and security rules before use.

**Not owned here:** event payloads (never inspected or validated); subscriptions, event types and event matching (Events); HTTP sending, attempts, retries, delivery state, connection-time SSRF protection (Deliveries).

## Rules

**Create / update**
- Create registers a URL under the authenticated account. Update may change the URL; ownership and signing credentials are preserved.
- All operations are scoped to the owning account (`AccountId` from the application/API boundary; independent of auth implementation).

**Destination validation (create and update)**
- `EndpointUrl` value object (Domain), format and basic security: absolute, HTTPS, no credentials or fragments.
- Destination validator (Infrastructure), network checks: reject localhost, disallowed hostname patterns, and private, loopback, link-local, reserved or otherwise disallowed resolved IPs. Reject if DNS fails, times out or returns nothing.
- This alone cannot prevent SSRF or DNS rebinding. Deliveries must independently revalidate at connection time and prevent rebinding and unsafe redirects.

**Lifecycle**
- `EndpointStatus`: `Active`, `Inactive`. Inactive endpoints are unavailable for new delivery execution; existing/pending deliveries follow Deliveries' lifecycle rules.
- Soft delete via `DeletedAt` (record kept, `Status` retained; deletion is separate from status).
- Deletion is terminal: no reactivation, update or other modification.

**Signing secrets**
- 256 bits of cryptographically secure random data.
- Protected with ASP.NET Core Data Protection before persisting; never stored in plaintext.
- Plaintext returned once, at creation; never in ordinary retrieval or update responses. Retrieval is restricted to authorized delivery flows.
- Rotation and its compatibility rules: not yet introduced; add when the product requires.

## Architecture (Clean Architecture: `Domain ← Application ← Infrastructure`)

Dependencies point inward. Domain depends on no infrastructure or application framework. Application depends on abstractions.

- **Domain:** `Endpoint` entity (account ownership, URL, status, `DeletedAt`), `EndpointStatus` enum, `EndpointUrl`, lifecycle operations and valid transitions. No DNS or IP checks.
- **Application:** use cases and services, ownership enforcement, coordination of validation, domain and persistence; repository abstractions; DTOs; contracts for destination validation, secret generation/protection and delivery details.
- **Infrastructure:** EF Core configuration and repository on shared `AppDbContext`, DNS/IP validator, secret generation, Data Protection, DI.

Illustrative layout (create only what's needed):

```text
Domain/{Entities/Endpoint.cs, Enums/EndpointStatus.cs, ValueObjects/EndpointUrl.cs}
Application/{Contracts, Dtos, Services}/
Infrastructure/{Persistence/{Configurations, Repositories}, Security}/
Infrastructure/DependencyInjection.cs
```

## Module boundaries
- Other modules use only narrow public application contracts exposing what the consumer needs, never Endpoints' internal layers, entities, repositories or tables. Sharing `AppDbContext` does not permit bypassing this.
- **Events** owns subscriptions and references endpoint IDs through application contracts.
- **Deliveries** gets URL and plaintext secret only via `IEndpointDeliveryDetailsProvider`, which returns data only for existing, active, non-deleted endpoints.
- Add other lookup/availability contracts only when a workflow requires them.

## Conventions
- Entities singular (`Endpoint`); commands imperative (`CreateEndpointCommand`); DTOs end in `Dto`; interfaces named by capability.
- DI via the module's extension method. Scoped: database-dependent services and repositories. Singleton allowed for stateless security components.
- EF Core configs follow platform database conventions; migrations live in centralized persistence infrastructure.
- `Core/BuildingBlocks` only for genuinely platform-wide abstractions.
- Follow platform exception and validation conventions; avoid module-specific exception hierarchies when shared ones suffice. Don't expose internal exception details in API responses.
- Structured logging with endpoint ID and account ID. Never log secrets, encryption keys or sensitive request data.

## Data Protection setup
- Configured centrally and consistently across instances, with a stable application name (shared protection scope).
- Key ring persisted in PostgreSQL, keys encrypted with a certificate. Certificate and key ring persist across restarts and instances.
- Certificate private key stays out of source control and images (deployment secrets, e.g. Docker secrets).
- Coordinate database and certificate backups; losing the certificate or historical keys can make secrets unrecoverable.

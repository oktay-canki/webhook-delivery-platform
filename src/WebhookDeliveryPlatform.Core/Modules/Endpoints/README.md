# Endpoints Module

## 1. Module Overview

The **Endpoints** module manages webhook destination registrations—the URLs to which the platform will deliver webhook events on behalf of authenticated accounts. It acts as the registry and configuration store for all webhook destinations within the system.

This module addresses the core concern of destination management: registering, updating, pausing, and removing webhook endpoints. It ensures that every destination is properly validated against security policies (HTTPS requirement, SSRF protections) before it can receive any deliveries.

The scope includes endpoint lifecycle management, signing secret generation for message authentication, and state control (Active/Inactive). The module does not process deliveries or determine which events to send—it merely defines where deliveries should be sent when matching subscriptions exist in the Events module.

## 2. Core Responsibilities

### Endpoint Registration
- **Create**: Accept new webhook destination URLs belonging to an authenticated account.
- **Validate Destinations**: Enforce security rules at registration and update time:
  - HTTPS is required for production environments
  - Private, loopback, link-local addresses are rejected (SSRF prevention)
  - Redirects are restricted to prevent bypassing destination checks
- **Sign Secret Generation**: Generate and store encrypted signing secrets for each endpoint. Secrets are never returned in API responses except where explicitly configured.

### Endpoint State Management
- **Lifecycle Control**: Transitions endpoints between `Active` and `Inactive` states. Inactive endpoints cannot receive new deliveries, but existing pending attempts continue processing.
- **Soft Deletion**: Removes endpoints via a `DeletedAt` timestamp for auditability while preserving historical records.
- **Ownership Enforcement**: Only the account owning an endpoint can manage it (update, pause, delete).

### Signing Support
- Provides signing secrets that are used by delivery workers to authenticate incoming webhook signatures (HMAC-SHA256).
- Secrets are encrypted at rest and managed securely within the module.

### What Belongs Elsewhere
- **Event Content**: The module knows destination URLs but does not inspect or validate event payloads—that's handled elsewhere.
- **Delivery Execution**: Processing HTTP requests, retries, and delivery state updates belong to the Deliveries module.
- **Subscription Matching**: Determining which events an endpoint receives belongs to the Events module; Endpoints only provides the list of subscribed event types for each destination.

## 3. Architectural Structure

The Endpoints module follows Clean Architecture:

### Domain Layer (`Domain`)
Contains pure domain models and business rules:
- `Endpoint` entity with fields: URL, signing secret reference, account reference, state, deletion timestamp
- Value objects such as `EndpointId`, `EventTypeId`, destination validation rules
- Business rules enforcing URL format, HTTPS requirement, SSRF restrictions, redirect limitations

### Application Layer (`Application`)
Contains use cases and public contracts:
- Repository interface for CRUD operations (`IEndpointRepository`)
- Service interfaces for endpoint management (`IEndpointService`)
- DTOs for API responses (endpoint summary without secret exposure)
- Validation logic using FluentValidation for URL format, state transitions, ownership checks

### Infrastructure Layer (`Infrastructure`)
Contains persistence and external integration implementations:
- EF Core entity configurations mapping `Endpoint` to database table
- Repository implementation using shared `AppDbContext`
- DI registration and configuration binding for endpoint-specific options
- Cryptographic operations for secret generation/storage (if not handled externally)

### Dependency Direction
```
Domain ← Application ← Infrastructure
```
No circular dependencies. Each layer only references inner layers.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules
- **Accounts**: Receives `AccountId` from authentication middleware. Ownership checks (`endpoint.AccountId == request.AccountId`) are enforced here before any modification is allowed.
- **Events**: Subscriptions reference endpoint identifiers, but subscription matching logic lives entirely in the Events module. This module only stores which event types each endpoint subscribes to (if such metadata is tracked at this layer).
- **Deliveries**: No direct repository access. The Delivery module uses the `AppDbContext` directly for delivery claims and state updates; it queries Endpoints through shared DbContext, not through an interface owned by this module.

### Public Contracts
Exposed application interfaces:
- `IEndpointCommand<T>` hierarchy (create, update, delete)
- `IEndpointQuery<T>` or query services as needed
- `ISigningSecretProvider` for retrieving secrets (optional external interface)

No repositories, entities, or validation logic are public outside the platform.

### Loose Coupling Mechanisms
- Endpoints module depends on `AccountId` context but not on any specific implementation.
- Delivery workers reference destination URLs via direct queries against the shared DbContext, avoiding a tight coupling to an endpoint-specific repository interface.
- Subscription state (event type bindings) may be persisted here or in the Events module; architectural decision depends on how subscription ownership is modelled.

## 5. Development Guidelines

### Organization Conventions
```
Domain/
  Endpoint.cs
  EndpointState.cs
  EventTypeId.cs
  ValueObjects/
    EndpointUrl.cs (validation, format rules)

Application/
  Commands/
    CreateEndpointCommand.cs
    UpdateEndpointCommand.cs
    PauseEndpointCommand.cs
    DeleteEndpointCommand.cs
    ValidateEndpointOwnershipHandler.cs
  Queries/
    GetEndpointByIdQuery.cs
    ListEndpointsForAccountQuery.cs
  Repositories/
    IEndpointRepository.cs
    ISubscriptionRepository.cs (if subscription data is tracked here)
  Dtos/
    EndpointSummaryDto.cs
    CreateEndpointDto.cs

Infrastructure/
  Persistence/
    Configurations/
      EndpointConfiguration.cs
      SubscriptionConfiguration.cs
  DependencyInjection.cs
```

### Separation of Concerns
- **Domain**: Entity lifecycle methods (e.g., `Activate()`, `Deactivate()`), validation invariants on URL format, ownership rules.
- **Application**: Command handlers, query services, DTO mappings, business-level validation using FluentValidation.
- **Infrastructure**: EF Core configurations, repository implementations, connection strings, encryption key management.

### Naming Conventions
- Entities are singular (`Endpoint`, `Subscription`)
- Commands follow imperative naming (`CreateEndpointCommand`)
- Dto types use `Dto` suffix and avoid duplication of entity properties not exposed to clients

### DI and Configuration
- Module-specific options define defaults for endpoint behavior (retry limits, secret rotation policies if tracked here)
- Binding configuration from environment variables or appsettings.json
- DI registration scopes endpoints repositories as scoped to the DB context lifetime

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence
- Pure domain logic is framework-agnostic and testable without infrastructure.
- Application layer exposes contracts that Infrastructure implements.
- Infrastructure contains all framework-specific code (EF Core, Serilog).

### Dependency Restrictions
- No external packages unless the feature specifically requires them (e.g., cryptography for secret storage).
- No direct references to other modules' internal layers; shared `AppDbContext` is the cross-cutting access point.
- Module compiles independently of platform-specific settings except those explicitly configured.

### Persistence Conventions
- Uses shared `AppDbContext` with schema-defined tables (`endpoints`, `subscriptions` if tracked here)
- Migrations are managed in Core/Infrastructure/Persistence, not within the module folder
- Soft deletion uses a standard `DeletedAt` pattern consistent across modules

### Exception Handling and Logging
- Throws platform exceptions for business errors (`ValidationException`, custom domain exceptions)
- Logs with structured properties (endpoint ID, account ID, operation)
- Never logs signing secrets or sensitive payload data

### Security Principles
- URL validation enforces HTTPS requirement in production mode
- SSRF protections are enforced at both registration and connection time
- Secrets are encrypted before persistence; never exposed in API responses
- Ownership checks occur before any write operation on the endpoint entity

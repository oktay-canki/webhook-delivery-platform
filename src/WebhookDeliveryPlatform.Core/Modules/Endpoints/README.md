# Endpoints Module

## 1. Module Overview

The **Endpoints** module manages webhook destination registrations—the URLs to which the platform delivers webhook events on behalf of authenticated accounts. It acts as the registry and configuration owner for webhook destinations within the system.

This module addresses the core concern of destination management: registering, updating, pausing, and removing webhook endpoints. It ensures that destination configuration satisfies the platform's security and business rules before an endpoint can be used.

The scope includes endpoint lifecycle management, signing secret generation and storage, and state control (`Active` / `Inactive`). The module does not process deliveries or determine which events an endpoint receives. Subscription management and event matching belong to the Events module.

## 2. Core Responsibilities

### Endpoint Registration

- **Create**: Accept new webhook destination URLs belonging to an authenticated account.
- **Validate Destinations**: Enforce destination configuration rules during registration and updates:
  - Enforce the platform's HTTPS policy.
  - Reject private, loopback, link-local, and otherwise disallowed destination addresses.
  - Apply URL and hostname validation rules.
  - Ensure destination validation cannot be bypassed through redirects or DNS resolution behavior.
- **Signing Secret Generation**: Generate and securely store signing secrets for endpoints. Secrets must not be persisted or exposed in plaintext beyond the operations that explicitly require them.

Destination validation during registration is not sufficient to prevent SSRF. The Deliveries module must also enforce network-level destination restrictions when establishing outbound connections.

### Endpoint State Management

- **Lifecycle Control**: Transition endpoints between `Active` and `Inactive` states.
- **Inactive Endpoints**: Inactive endpoints must not receive new deliveries. The handling of deliveries already created or pending must follow the platform's defined delivery lifecycle rules.
- **Soft Deletion**: Remove endpoints using a `DeletedAt` timestamp where historical records and referential integrity need to be preserved.
- **Ownership Enforcement**: Only the account that owns an endpoint can manage it, including updating, pausing, and deleting it.

### Signing Support

- Generate and manage signing secrets used to authenticate webhook requests.
- Provide authorized application-level access to signing secrets for delivery execution.
- Protect secrets at rest using encryption and prevent accidental exposure through API responses, logs, or error messages.
- Support secret rotation according to the platform's defined lifecycle and compatibility rules.

### What Belongs Elsewhere

- **Event Content**: The module manages destination configuration but does not inspect or validate customer event payloads.
- **Subscription Management**: The Events module owns event subscriptions and determines which event types an endpoint receives.
- **Delivery Execution**: Sending HTTP requests, recording attempts, managing retries, and updating delivery state belong to the Deliveries module.
- **Outbound Network Security**: The Deliveries module must enforce SSRF protections at connection time. Endpoint registration validation does not replace these protections.

## 3. Architectural Structure

The Endpoints module follows Clean Architecture.

### Domain Layer (`Domain`)

Contains endpoint domain models and business rules:

- `Endpoint` entity, including destination URL, account reference, state, and deletion timestamp.
- Endpoint-specific value objects and identifiers, such as `EndpointId` and `EndpointUrl`.
- Domain rules governing endpoint lifecycle and valid state transitions.
- Business invariants that can be enforced independently of infrastructure.

URL parsing and basic format rules may be represented in domain value objects. Network-dependent security checks, such as DNS resolution and resolved IP address validation, belong outside the domain layer.

### Application Layer (`Application`)

Contains endpoint use cases and public application contracts:

- Commands and queries for endpoint management.
- Repository abstractions used by endpoint application logic.
- Application services and contracts exposed to other modules where necessary.
- DTOs for endpoint data exposed through the API or internal application contracts.
- Application-level validation, including ownership checks and coordination of destination security validation.

Signing secret access should be exposed through a narrowly scoped application contract when another module requires it. Internal repositories and domain entities should not be exposed across module boundaries.

### Infrastructure Layer (`Infrastructure`)

Contains persistence and external integration implementations:

- EF Core entity configurations mapping endpoint entities to the shared database.
- Repository implementations using the shared `AppDbContext`.
- DI registration and configuration binding for endpoint-specific options.
- Cryptographic implementations for signing secret generation, encryption, and retrieval.
- Implementations of infrastructure-dependent destination validation where required.

### Dependency Direction

```text
Domain ← Application ← Infrastructure
```

Dependencies point inward. Domain has no dependency on Application or Infrastructure, and Application does not depend on Infrastructure implementations.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules

- **Accounts**: Receives the authenticated `AccountId` through the application/API boundary. The Endpoints module enforces ownership by verifying that the endpoint belongs to the authenticated account before allowing account-scoped operations.
- **Events**: The Events module owns subscriptions and event-to-endpoint matching. It references endpoint identifiers through appropriate application contracts rather than accessing Endpoints internals.
- **Deliveries**: The Deliveries module needs destination configuration and signing secrets when executing webhook requests. It obtains the required information through public application contracts exposed by Endpoints. It must not access endpoint repositories, entities, or tables directly.

### Public Contracts

The module may expose application-level contracts for operations required by other modules, such as:

- Endpoint lookup for delivery execution.
- Retrieval of signing secrets through an appropriately restricted provider contract.
- Endpoint state or availability information where required by another module's use cases.

API-facing endpoint commands and queries remain internal to the module unless another module has a genuine application-level need for them.

No domain entities, internal repositories, or infrastructure implementations are exposed outside the module.

### Loose Coupling Mechanisms

- The Endpoints module depends on the authenticated account context, not on a specific authentication implementation.
- Other modules interact with endpoint data through public application contracts rather than shared database access.
- Subscription state and event type bindings are owned by the Events module, not by Endpoints.
- Signing secret retrieval is exposed through a narrowly scoped contract rather than exposing endpoint persistence or secret storage details.
- Shared persistence infrastructure does not remove module ownership boundaries. Sharing `AppDbContext` does not authorize one module to access another module's internal data directly.

## 5. Development Guidelines

### Organization Conventions

Keep files organized by architectural layer and feature responsibility. The following is an illustrative structure, not a requirement to create every folder or type:

```text
Domain/
  Endpoint.cs
  EndpointState.cs
  ValueObjects/
    EndpointUrl.cs

Application/
  Commands/
  Queries/
  Contracts/
  Repositories/
  Dtos/

Infrastructure/
  Persistence/
    Configurations/
  Security/
  DependencyInjection.cs
```

### Separation of Concerns

- **Domain**: Endpoint lifecycle behavior, valid state transitions, and domain invariants.
- **Application**: Endpoint use cases, ownership enforcement, application contracts, and coordination of validation and persistence.
- **Infrastructure**: EF Core configurations, repository implementations, cryptographic operations, encryption key integration, and external security checks.

### Naming Conventions

- Entities are singular (`Endpoint`).
- Commands use imperative naming (`CreateEndpointCommand`).
- DTO types use the `Dto` suffix and expose only data appropriate for their intended consumers.
- Public application contracts should describe the capability they expose without leaking internal implementation details.

### DI and Configuration

- Module-specific options define endpoint-related behavior, such as destination security policies and signing secret configuration.
- Configuration is bound through the module's composition root.
- Endpoint repositories and other database-dependent services are scoped to the `AppDbContext` lifetime.
- Cryptographic keys and encryption configuration must be supplied through secure configuration or an appropriate secret-management mechanism.

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence

- Domain logic remains framework-agnostic and testable without infrastructure.
- Application defines use cases and contracts; Infrastructure implements persistence and external integrations.
- Framework-specific code, including EF Core and cryptographic infrastructure, stays outside Domain.

### Dependency Restrictions

- No direct references to other modules' internal layers, entities, or repositories.
- Cross-module interactions use public application contracts.
- Shared `AppDbContext` is a persistence mechanism, not permission to bypass module boundaries.
- Shared technical abstractions belong in `Core/BuildingBlocks` when they are genuinely platform-wide concerns.
- Avoid adding dependencies unless a feature requires them.

### Persistence Conventions

- Uses the shared `AppDbContext` for endpoint persistence.
- Endpoint tables and related persistence configuration follow the platform's database conventions.
- Migrations are managed through the platform's centralized persistence infrastructure.
- Soft deletion follows the platform's established `DeletedAt` conventions where applicable.
- Signing secrets must be encrypted before persistence and must never be stored as plaintext.

### Exception Handling and Logging

- Use the platform's established exception and validation conventions for business and application errors.
- Log structured properties such as endpoint ID, account ID, and operation.
- Never log signing secrets, encryption keys, or sensitive request data.
- Avoid exposing internal exception details through API responses.

### Security Principles

- Enforce the platform's HTTPS policy for endpoint destinations.
- Validate URLs and reject disallowed destination addresses during registration and updates.
- Enforce SSRF protections again when outbound connections are established, including protection against DNS rebinding and redirects that lead to disallowed destinations.
- Do not rely exclusively on registration-time DNS resolution to establish that a destination is safe.
- Signing secrets are encrypted at rest and never exposed through ordinary API responses.
- If the product supports revealing a secret during creation or rotation, make that an explicit, restricted operation rather than a general endpoint retrieval behavior.
- Enforce account ownership before allowing endpoint modifications.
- Keep secret retrieval restricted to the application flows that require it.

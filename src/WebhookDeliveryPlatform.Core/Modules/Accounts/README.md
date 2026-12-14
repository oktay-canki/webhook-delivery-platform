# Accounts Module

## 1. Module Overview

The **Accounts** module is responsible for managing user accounts and their authentication credentials within the Webhook Delivery Platform. It serves as the security boundary for all platform operations, ensuring that only authenticated and authorized clients can interact with the system.

This module addresses the fundamental concern of identity management in a service-to-service architecture. Unlike traditional applications with user-facing login systems, this module manages API keys associated with provisioned accounts—primarily used for automated integrations between external services and the webhook platform.

The scope is intentionally narrow: it owns only account lifecycle (creation and status management) and credential storage (API keys). It does not handle business operations like endpoints, events, or deliveries; those are responsibilities of other modules that consume the account authentication context provided by this module.

## 2. Core Responsibilities

### Account Management
- **Account Lifecycle**: Provisioning accounts with `Active` or `Inactive` states. New accounts default to `Active`. Deletion is not supported in the initial implementation.
- **Status Enforcement**: The `Active/Inactive` state controls whether an account can authenticate requests, independent of API key status.
- **Credential Storage**: Securely storing and validating API keys as cryptographic hashes. Keys are never exposed in plaintext or returned to clients.

### Authentication Context
- On successful authentication, the module provides the `AccountId` context that other modules use for ownership enforcement.
- It does not expose user identity beyond the account level, maintaining a principle of minimal information exposure.

### What Belongs Elsewhere
- **API Key Generation**: While the module stores keys, their generation parameters (salt length, hashing algorithm) are infrastructure concerns handled by the `Infrastructure` layer.
- **Endpoint Management**: Accounts own endpoints via references, but endpoint CRUD operations belong to the Endpoints module.
- **Event/Subscription Logic**: No involvement in event matching or subscription management.

## 3. Architectural Structure

The Accounts module follows Clean Architecture with three distinct layers:

### Domain Layer (`Domain`)
Contains pure business entities and concepts independent of any framework:
- `Account` entity representing an authenticated client on the platform
- `ApiKey` entity or value object representing cryptographic credentials
- Value objects such as `AccountId` (UUID-based identifier)
- Business rules enforcing state transitions (e.g., `Inactive` accounts cannot authenticate)
- No dependencies on external systems, frameworks, or modules

### Application Layer (`Application`)
Contains use cases and application interfaces:
- Repository interfaces for `IAccountRepository`, `IapiKeyRepository`
- Service interfaces defining public contracts for authentication and account lookups
- DTOs for API responses (e.g., simplified account information without exposing keys)
- Validation logic at the application boundary using FluentValidation

### Infrastructure Layer (`Infrastructure`)
Contains persistence and operational implementations:
- EF Core entity configurations for `Account` and `ApiKey`
- Repository implementations using the shared `AppDbContext`
- DI registration for modules, options binding, and service lifetimes
- Any cryptographic operations (hashing API keys)

### Dependency Direction
All dependencies point inward:
```
Domain ← Application ← Infrastructure
```
The Domain layer has no dependencies on Application or Infrastructure. The Application layer depends only on the Domain. The Infrastructure layer depends on both Domain and Application.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules
- **API**: Receives HTTP requests for authentication; validates API keys and returns authenticated `AccountId` context.
- **Endpoints/Events/Deliveries**: Do not interact directly with Accounts entities or repositories. Instead, they receive the `AccountId` in request scope or injected contexts, then enforce ownership on their own data using business rules (e.g., "endpoint must belong to this account").
- **BuildingBlocks**: Shares common exceptions (`ValidationException`, `NotFoundException`) and configuration options registration patterns.

### Public Contracts
The module exposes:
- `IAddAccountCommand` or similar application commands for creating accounts
- `IAuthenticateRequestHandler` interface (or equivalent) for authentication operations
- Configuration options for account-specific settings (via dependency injection)

No internal repositories, EF Core entities, or validation logic are exposed externally.

### Loose Coupling Mechanisms
- Authentication result (`AccountId`) is passed through middleware or scoped services, not through shared state.
- Other modules enforce account ownership via their own business rules and repository patterns.
- The module does not depend on the status of other modules (endpoints, events, deliveries) to function.

## 5. Development Guidelines

### Organization Conventions
```
Domain/
  Account.cs
  ApiKey.cs
  AccountState.cs (enum if applicable)

Application/
  Commands/
    CreateAccountCommand.cs
    AuthenticateRequestHandler.cs
  Queries/
    GetAccountByIdQuery.cs
  Repositories/
    IAccountRepository.cs
    IApiKeyRepository.cs
  Dtos/
    AccountDto.cs
    AuthenticationResult.cs

Infrastructure/
  Persistence/
    Configurations/
      AccountConfiguration.cs
      ApiKeyConfiguration.cs
  AccountingDependencyInjection.cs (or similar)
```

### Separation of Concerns
- **Domain logic** stays on entities and value objects. Avoid placing business rules in services or handlers.
- **Validation** belongs to application layer commands, queries, and DTOs, not domain constructors unless it's a pure invariant.
- **Persistence details** (EF Core tracking, database columns) live exclusively in Infrastructure.

### Naming Conventions
- Entities use singular nouns (`Account`, `ApiKey`)
- Domain events are action-oriented (`AccountCreated`, `ApiKeyRevoked`)
- Repository methods use standard CRUD naming patterns (`GetById`, `Add`, `Remove`)

### DI and Configuration
- Module-specific options bind via `IOptions<T>` pattern
- DI registration defines service lifetimes (scoped for repositories, transient for commands)
- Validate configuration on startup through `ValidateOnStart()`

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence
- The module is self-contained: it compiles without references to other modules or infrastructure outside its layers.
- Domain objects never reference frameworks like EF Core, ASP.NET Core, or Serilog.
- Application interfaces are framework-neutral; implementations live in Infrastructure.

### Dependency Restrictions
- No external package dependencies beyond shared platforms (e.g., .NET, FluentValidation).
- No transitive references to other modules' internal layers.
- The module's `Infrastructure` layer only references its own `Domain` and `Application`.

### Persistence Conventions
- Uses the shared `AppDbContext` from Core/Infrastructure/Persistence.
- Entity configurations map to database tables following platform conventions (schema, table naming).
- Migrations are managed separately at the Infrastructure level.

### Exception Handling
- Uses platform exceptions (`ValidationException`, `NotFoundException`) consistently.
- Avoids exposing internal stack traces or sensitive details in error responses.
- Logs with `ILogger<T>` using Serilog; never logs secrets or credentials.

### Security
- API keys are stored as hashes (cryptographic). Plaintext keys never exist in code, logs, or database.
- Authentication checks both account status and key validity.
- Responses to clients omit sensitive fields (e.g., key material, internal IDs).

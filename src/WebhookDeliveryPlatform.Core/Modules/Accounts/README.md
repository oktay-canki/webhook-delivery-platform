# Accounts Module

## 1. Module Overview

The **Accounts** module is responsible for managing account lifecycle and API key authentication within the Webhook Delivery Platform.

It provides the authentication boundary for client-facing platform operations. Unlike traditional applications with user-facing login systems, the platform uses API keys associated with provisioned accounts, primarily for automated integrations between external services and the webhook platform.

The module has a deliberately narrow scope:

- Account provisioning and status management.
- API key generation, storage, validation, and revocation.
- Providing the authenticated `AccountId` context to the API.

It does not manage endpoints, events, subscriptions, or deliveries. Those responsibilities belong to their respective modules.

## 2. Core Responsibilities

### Account Management

- **Account Lifecycle:** Accounts are provisioned manually. New accounts default to `Active`.
- **Status Management:** Accounts have two states: `Active` and `Inactive`.
- **Authentication Eligibility:** Inactive accounts cannot authenticate, regardless of whether their API keys are otherwise valid.
- **Deletion:** Account deletion is not supported initially.

### API Key Management

- **Credential Generation:** API keys are generated for individual accounts.
- **Secure Storage:** API keys are stored as cryptographic hashes. Plaintext keys are never persisted.
- **Authentication:** Presented API keys are validated against their stored hashes.
- **Revocation:** Keys can be revoked independently.
- **Expiration:** API keys do not expire automatically.
- **Rotation:** Issuing a replacement key does not automatically revoke existing keys.

Plaintext API keys necessarily exist temporarily during generation and when presented by clients for authentication. They must never be persisted, logged, or exposed through ordinary API responses.

### Authentication Context

On successful authentication, the module provides the authenticated `AccountId`.

The API uses this identity context when processing authenticated requests. Other modules use the account identifier to enforce ownership of their own resources.

The Accounts module does not manage authorization rules for resources owned by other modules.

### What Belongs Elsewhere

- **Endpoint Management:** Endpoint creation, modification, and deletion belong to the Endpoints module.
- **Event and Subscription Logic:** Event ingestion, idempotency, subscription management, and event matching belong to the Events module.
- **Delivery Management:** Delivery execution, retry handling, and delivery history belong to the Deliveries module.
- **HTTP Authentication Pipeline:** HTTP middleware and authentication integration belong to the API composition and request-handling infrastructure. Credential validation itself belongs to Accounts.

## 3. Architectural Structure

The Accounts module follows Clean Architecture with three distinct layers.

### Domain Layer (`Domain`)

Contains account-related business concepts and invariants independently of infrastructure.

Responsibilities include:

- `Account` entity representing a platform account.
- `ApiKey` entity or value object representing an account credential, according to the domain model.
- Account and API key state management.
- Business rules governing account status and credential validity.
- Domain-level invariants that must remain true regardless of how the application is accessed.

The Domain layer must not depend on EF Core, ASP.NET Core, or infrastructure implementations.

### Application Layer (`Application`)

Contains account-related use cases and application interfaces.

Responsibilities include:

- Account provisioning and status management use cases.
- API key generation and revocation workflows.
- Authentication and credential validation workflows.
- Repository interfaces for account and API key persistence.
- Public application contracts required by the API or other platform components.
- Application-level validation and orchestration.

Public contracts should expose only the information consumers need. Internal domain entities and repository implementations must not be exposed.

### Infrastructure Layer (`Infrastructure`)

Implements persistence and external technical concerns required by the Accounts module.

Responsibilities include:

- EF Core configurations for account-related entities.
- Repository implementations using the shared `AppDbContext`.
- Cryptographic implementations required for API key generation and hashing.
- Dependency injection registration for module services.
- Configuration binding and validation where applicable.

Infrastructure implements the abstractions defined by the Application layer and depends on the module's Domain layer.

### Dependency Direction

```text
Domain ← Application ← Infrastructure
```

The Domain layer has no dependencies on Application or Infrastructure. Application depends on Domain, and Infrastructure depends on both.

The module uses shared platform infrastructure where required, including the shared `AppDbContext` and technical abstractions in `BuildingBlocks`.

## 4. Module Boundaries and Interactions

### Interaction with Other Components

- **API:** Integrates with Accounts for API key authentication and receives the authenticated `AccountId` context.
- **Endpoints:** Uses the authenticated account identity to enforce ownership of endpoint resources. It does not access Accounts repositories or entities.
- **Events:** Uses the authenticated account identity to enforce ownership of events and subscriptions.
- **Deliveries:** Uses account ownership information when authorizing access to delivery-related resources.
- **BuildingBlocks:** Uses shared technical abstractions where required. Business-specific account behavior remains within Accounts.

### Public Contracts

The module exposes application-level interfaces required by external consumers.

These contracts may include:

- Account provisioning and management operations.
- API key authentication and validation operations.
- Account-related lookup operations where required.

Exact interface names, namespaces, DTOs, and registration methods are defined by the actual implementation. This document describes responsibilities rather than prescribing hypothetical class names or folder structures.

No internal repositories, EF Core entities, or domain implementation details should be exposed through public module contracts.

### Loose Coupling

- Authentication produces an `AccountId` that is passed through the API request context.
- Other modules enforce ownership through their own application and domain logic.
- Other modules must not query Accounts repositories or directly access its persistence entities.
- Accounts does not depend on the internal implementation or operational state of Endpoints, Events, or Deliveries.

## 5. Development Guidelines

### Separation of Concerns

- **Domain logic:** Account and credential business invariants belong in the Domain layer.
- **Application logic:** Use cases, orchestration, and application contracts belong in the Application layer.
- **Infrastructure:** EF Core configurations, repository implementations, and cryptographic integrations belong in Infrastructure.
- **HTTP concerns:** Authentication middleware and HTTP-specific behavior belong in the API layer.
- **Cross-module access:** Other modules consume public application contracts rather than internal Accounts implementation details.

### Dependency Injection and Configuration

- Follow the existing module registration entry points and dependency injection conventions.
- Register account-specific services through the Accounts module's composition root.
- Respect service lifetimes and avoid capturing scoped services in long-lived components.
- Use the existing Options Pattern and startup validation conventions when configuration is required.
- Do not introduce configuration keys, defaults, or service lifetimes without a concrete requirement.

### Persistence

- Use the shared `AppDbContext` and existing EF Core configuration patterns.
- Keep account-related entity configurations and repository implementations within the Accounts module.
- Repository methods stage changes; they do not independently commit.
- Application operations persist changes through `IUnitOfWork.SaveChangesAsync`.
- Preserve account and credential integrity through appropriate database constraints and concurrency handling.

## 6. Architectural Constraints and Principles

### Clean Architecture

- Account business rules remain independent of infrastructure.
- Domain objects must not reference EF Core, ASP.NET Core, or Serilog.
- Application interfaces remain independent of infrastructure implementations.
- Infrastructure implements the abstractions defined by the inner layers.
- Do not introduce dependencies on another module's internal layers.

### Persistence

- Accounts uses the shared `AppDbContext` from Core infrastructure.
- Entity configurations follow the platform's existing EF Core conventions.
- Migrations are managed through the shared persistence infrastructure.
- Account-related persistence changes must preserve existing ownership and credential invariants.

### Exception Handling and Logging

- Follow the platform's established exception handling conventions.
- Use `ILogger<T>` for application logging; Serilog is the configured logging provider.
- Never log plaintext API keys, stored hashes, or other sensitive credential material.
- Do not expose stack traces, internal infrastructure details, or sensitive information through client-facing errors.

### Security

- Store API keys as cryptographic hashes, never plaintext.
- Validate both account status and API key validity during authentication.
- Ensure revoked API keys cannot authenticate subsequent requests.
- Never return plaintext credentials or stored hashes through ordinary API responses.
- Ensure credential generation and validation use the established secure cryptographic implementation.
- Avoid leaking credential material through logs, exceptions, debugging output, or telemetry.
- Enforce account ownership in the modules responsible for the corresponding resources.

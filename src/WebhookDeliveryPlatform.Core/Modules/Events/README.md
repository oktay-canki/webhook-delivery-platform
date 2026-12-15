# Events Module

## 1. Module Overview

The **Events** module is the central hub for customer event ingestion, subscription management, and subscription matching within the Webhook Delivery Platform. It owns the lifecycle of customer-submitted webhook events and determines which endpoints should receive each event based on subscription rules.

This module addresses two critical business concerns:

1. **Event Ingestion**: Accepting and persisting events submitted by authenticated clients with proper idempotency guarantees.
2. **Subscription Matching**: Determining which endpoints are subscribed to each ingested event and coordinating the creation of corresponding deliveries.

The scope is intentionally focused on the event pipeline itself. The module does not execute HTTP requests, process delivery attempts, or manage delivery retries—those responsibilities belong to the Deliveries module. It also does not manage endpoint configuration; that belongs to the Endpoints module.

Customer-submitted webhook events are distinct from internal application events used for in-process communication between application components. The latter are shared technical infrastructure provided through `Core/BuildingBlocks`.

## 2. Core Responsibilities

### Event Ingestion

- **Reception**: Accept individual event submissions through authenticated API operations.
- **Idempotency Handling**: Enforce idempotency key uniqueness per account.
  - Reusing a key with the same payload returns the original event rather than creating a duplicate.
  - Reusing a key with a different payload is rejected.
  - Idempotency must be enforced atomically to prevent concurrent requests from creating duplicates.
- **Persistence**: Persist accepted events and coordinate delivery creation and Outbox records within the appropriate unit-of-work boundary.
- **Metadata Capture**: Record event type, timestamp, account association, idempotency information, and payload.
- **Payload Handling**: Persist customer payloads as JSON without interpreting their business-specific structure.

### Subscription Management

- **Registration**: Create subscriptions that associate an endpoint with one or more event types.
- **Matching Rules**: Support exact event type matching and the global wildcard `*`, which matches any event type.
- **Lifecycle Control**: Enable and disable subscriptions. Disabled subscriptions do not participate in matching. Deleted subscriptions are excluded from future matches.
- **Ownership Enforcement**: Ensure subscriptions belong to the appropriate account and endpoint. Only the owning account can manage them.

### Event Matching

- **Subscription Lookup**: Find enabled subscriptions matching an ingested event's type.
- **Wildcard Support**: Support exact matching and the global wildcard `*`.
- **Namespace Wildcards**: Patterns such as `order.*` are not supported in the initial design.
- **Delivery Creation**: Coordinate delivery creation for matching endpoints through the Deliveries module's public application contract.
- **Separation from Execution**: Matching and delivery creation do not execute HTTP requests or manage delivery attempts.

### What Belongs Elsewhere

- **Event Payload Processing**: Customer payloads are persisted as opaque JSON. Business-specific payload interpretation belongs to the consuming application or customer.
- **Endpoint Management**: Endpoint registration, destination URL validation, signing secrets, and endpoint state belong to the Endpoints module.
- **Delivery Lifecycle**: Delivery records, execution, retries, leases, and failure handling belong to the Deliveries module.
- **Outbound HTTP Execution**: Actual webhook requests are executed by the Worker through the Deliveries module.
- **Internal Application Events**: Shared dispatching abstractions belong in `Core/BuildingBlocks`; individual application events and their handlers belong to the application functionality that owns them.

## 3. Architectural Structure

The Events module follows Clean Architecture.

### Domain Layer (`Domain`)

Contains event and subscription domain models and business rules:

- `Event` entity representing a customer-submitted webhook event.
- `Subscription` entity associating an endpoint with subscribed event types.
- Value objects and identifiers such as `EventId`, `EventType`, and `IdempotencyKey`.
- Subscription matching rules, including exact matching and global wildcard behavior.
- Domain invariants governing event and subscription lifecycle.

Payload format validation should ensure that submitted data is valid JSON and satisfies platform-level constraints. Business-specific JSON schema validation is not part of the initial design unless explicitly introduced as a requirement.

### Application Layer (`Application`)

Contains event ingestion, subscription management, matching use cases, and public application contracts:

- Commands and queries for event ingestion and subscription management.
- Repository abstractions for Events-owned persistence.
- Application services coordinating matching and delivery creation.
- Public contracts required by other modules.
- Application-level validation for idempotency, payload size and format, and subscription ownership.
- Unit-of-work coordination for persistence operations that must succeed or fail together.

The application layer coordinates with Endpoints and Deliveries through their public application contracts. It must not access their internal repositories or domain entities.

### Infrastructure Layer (`Infrastructure`)

Contains persistence and operational implementations:

- EF Core configurations for Event and Subscription entities.
- Repository implementations using the shared `AppDbContext`.
- Persistence support for idempotency constraints.
- Integration with the shared unit-of-work abstraction.
- DI registration and configuration binding.
- Outbox persistence and integration where required by the event processing workflow.

### Dependency Direction

```text
Domain ← Application ← Infrastructure
```

All dependencies point inward. Domain has no dependency on Application or Infrastructure, and Application does not depend on Infrastructure implementations.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules

- **Accounts**: Receives the authenticated `AccountId` through the application/API boundary. Event ingestion and subscription operations use this account context to enforce ownership and scope idempotency keys.
- **Endpoints**: Subscription management requires endpoint validation and ownership verification. These operations use public application contracts exposed by Endpoints rather than accessing its repositories, entities, or tables directly.
- **Deliveries**: The Events module determines which endpoints match an event and coordinates delivery creation through a public application contract. Deliveries owns delivery records and their lifecycle, including execution, retries, and failure handling.
- **Core/BuildingBlocks**: Uses shared technical abstractions such as the unit-of-work interface and application event dispatcher where appropriate. These abstractions do not transfer ownership of business logic between modules.

### Public Contracts

The module may expose application-level contracts for capabilities required by other modules, such as:

- Event submission and event lookup where required by platform workflows.
- Subscription lookup or management where another module has a legitimate application-level need.
- Event-to-endpoint matching where matching is required outside the module.

The module also consumes public contracts exposed by Endpoints and Deliveries.

Public contracts should represent application capabilities rather than expose internal repository interfaces, domain entities, or infrastructure implementations.

### Loose Coupling Mechanisms

- Event persistence, matching, and delivery creation are coordinated through application-level workflows.
- Subscription state is independent of delivery processing. Delivery state transitions do not modify subscriptions.
- Matching logic is independent of HTTP transport and delivery execution.
- Cross-module interactions use public application contracts rather than direct database access.
- Outbox records provide durable work distribution where processing must continue independently of the originating API request.
- In-process application events provide lightweight notifications within a process; they do not replace the Outbox or provide durable delivery guarantees.

### Transaction and Messaging Boundaries

Event ingestion may require multiple related persistence operations:

- Persisting the accepted event.
- Creating delivery records for matching subscriptions.
- Persisting Outbox messages required for subsequent background processing.

When these operations must succeed or fail together, they should participate in the same database transaction through the shared unit-of-work boundary.

The Events module coordinates the workflow, while each module retains ownership of its own domain behavior and persistence abstractions.

RabbitMQ is used to distribute background work between processes. PostgreSQL remains the authoritative store for persisted event, delivery, and Outbox state. Message publication and consumption must account for retries and duplicate processing.

## 5. Development Guidelines

### Organization Conventions

Keep files organized by architectural layer and feature responsibility. The following is an illustrative structure, not a requirement to create every folder or type:

```text
Domain/
  Event.cs
  Subscription.cs
  ValueObjects/
    EventType.cs
    IdempotencyKey.cs

Application/
  Commands/
    SubmitEventCommand.cs
    CreateSubscriptionCommand.cs
    UpdateSubscriptionStateCommand.cs
    DeleteSubscriptionCommand.cs
  Queries/
    GetEventByIdQuery.cs
    ListSubscriptionsForEndpointQuery.cs
  Services/
  Contracts/
  Repositories/

Infrastructure/
  Persistence/
    Configurations/
      EventConfiguration.cs
      SubscriptionConfiguration.cs
  DependencyInjection.cs
```

### Separation of Concerns

- **Domain**: Event and subscription behavior, lifecycle invariants, idempotency-related domain rules, and subscription matching rules.
- **Application**: Command and query handling, payload validation, ownership enforcement, delivery creation coordination, and DTO mapping.
- **Infrastructure**: EF Core configurations, repository implementations, persistence constraints, and Outbox integration.

### Naming Conventions

- Commands use action-oriented names (`SubmitEvent`, `CreateSubscription`).
- Queries describe the requested information (`GetEventById`, `ListSubscriptionsForEndpoint`).
- Event types follow a consistent naming convention, such as `order.created` or `payment.completed`.
- The global wildcard is represented by `*`. Namespace wildcard patterns such as `order.*` are not supported in the initial design.

### DI and Configuration

- Module-specific options define event processing constraints, such as maximum payload size and other ingestion limits.
- Service lifetimes follow the platform's established conventions.
- Repository-backed services are scoped to the `AppDbContext` lifetime.
- Validation and configuration should use the platform's established options and validation patterns.
- Module-specific application handlers and services are registered through the Events module's composition root.

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence

- Domain logic remains framework-agnostic and testable without EF Core or ASP.NET Core dependencies.
- Application defines use cases and contracts; Infrastructure implements persistence and external integrations.
- Infrastructure contains persistence-specific and framework-dependent code.

### Dependency Restrictions

- No direct references to other modules' internal layers, repositories, or domain entities.
- Cross-module interactions use public application contracts.
- Sharing `AppDbContext` does not authorize direct access to another module's tables or persistence abstractions.
- The Events module must not depend on delivery execution or HTTP transport implementations.
- Shared technical abstractions belong in `Core/BuildingBlocks` when they are genuinely platform-wide concerns.
- No circular references between modules.

### Persistence Conventions

- Uses the shared `AppDbContext` for Events-owned persistence.
- Event and subscription tables follow the platform's database and schema conventions.
- Idempotency uniqueness must be enforced at the persistence boundary to remain safe under concurrent requests.
- Outbox records participate in the appropriate transaction when they represent work resulting from event ingestion.
- Migrations are managed centrally through the platform's persistence infrastructure.

### Exception Handling and Logging

- Use the platform's established exception and validation conventions for business and application errors, including idempotency conflicts and invalid submissions.
- Log structured properties such as event ID, account ID, and operation type.
- Never log full customer payloads, signing secrets, or other sensitive data.
- Avoid exposing internal exception details through API responses.

### Security Principles

- Enforce account ownership and authorization before subscription modifications.
- Scope idempotency keys to the authenticated account.
- Reject reuse of an idempotency key with a different payload.
- Validate payload format and enforce configured payload size limits.
- Persist customer payloads as JSON without interpreting their business-specific structure.
- Avoid logging sensitive payload data or exposing internal identifiers unnecessarily.
- Do not bypass Endpoints ownership and validation rules or Deliveries execution security through direct database access.

### Application Events and Customer Events

The Events module manages customer-submitted webhook events. These are business data persisted by the platform and eventually associated with deliveries.

Application events are a separate technical mechanism:

- `IApplicationEvent` represents an in-process application notification.
- `IApplicationEventHandler<TEvent>` defines a handler for an application event.
- `IApplicationEventDispatcher` dispatches application events to registered handlers.
- The shared dispatcher implementation and abstractions belong in `Core/BuildingBlocks`.
- Events owned by this module may be published as application events when other in-process application components need notification.
- Application event dispatch is not durable and does not replace transactional Outbox messaging.

Use the Outbox and RabbitMQ when work must survive process restarts, cross process boundaries, or be retried independently.

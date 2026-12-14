# Events Module

## 1. Module Overview

The **Events** module is the central hub for event ingestion, subscription management, and matching logic within the Webhook Delivery Platform. It owns the lifecycle of webhook events from submission to delivery creation—including determining which endpoints should receive each event based on subscription rules.

This module addresses two critical business concerns:
1. **Event Ingestion**: Accepting and persisting events submitted by external clients with proper idempotency guarantees.
2. **Subscription Matching**: Deciding which endpoints (and thus deliveries) correspond to each ingested event.

The scope is intentionally focused on the event pipeline itself. The module does not process deliveries, execute HTTP requests, or manage delivery retries—those belong to the Deliveries module. It also does not manage endpoint configurations; it only uses endpoint identifiers stored elsewhere for matching purposes.

## 2. Core Responsibilities

### Event Ingestion
- **Reception**: Accept individual event submissions via authenticated API calls.
- **Idempotency Handling**: Enforce idempotency key uniqueness per account. Reusing a key returns the original event ID; mismatched payloads with reused keys are rejected.
- **Persistence**: Store events atomically with any associated Outbox messages and delivery references (via Unit of Work).
- **Metadata Capture**: Record `eventType`, timestamp, source information, and payload.

### Subscription Management
- **Registration**: Create subscriptions that bind an endpoint to one or more event types (exact match or global wildcard `*`).
- **Lifecycle Control**: Enable/disable subscriptions; disabled subscriptions do not participate in matching. Deleting a subscription removes it from future matches.
- **Ownership Enforcement**: Subscriptions are owned by endpoints and accounts; only the owner can modify or remove them.

### Event Matching
- **Subscription Lookup**: Find all enabled subscriptions for an endpoint given its registered event types.
- **Wildcard Support**: Support exact match and global wildcard `*` (which matches any event type). Namespace wildcards (e.g., `order.*`) are not supported in the initial design.
- **Delivery Triggering**: For each enabled matching subscription, trigger a delivery creation—but do not execute the delivery itself.

### What Belongs Elsewhere
- **Event Payload Processing**: The module persists payloads as opaque JSON without interpreting their structure.
- **Delivery Execution**: Processing HTTP requests to endpoints belongs to the Worker/Deliveries module.
- **Endpoint CRUD Operations**: Endpoint registration and management belong to the Endpoints module.

## 3. Architectural Structure

The Events module follows Clean Architecture:

### Domain Layer (`Domain`)
Contains pure event-driven models and rules:
- `Event` entity with idempotency key, event type, payload, timestamp, status
- `Subscription` entity linking endpoint to event types with enabled/disabled state
- Value objects such as `EventId`, `EventType`
- Matching rules (exact match vs wildcard), payload validation (JSON schema if enforced)

### Application Layer (`Application`)
Contains use cases and public contracts:
- Repository interfaces (`IEventRepository`, `ISubscriptionRepository`)
- Service interfaces for event ingestion and subscription management
- Command/Query handlers using CQRS or similar patterns
- FluentValidation rules for idempotency, payload format, subscription ownership

### Infrastructure Layer (`Infrastructure`)
Contains persistence and operational implementations:
- EF Core configurations for Event and Subscription entities
- Repository implementations using shared `AppDbContext`
- Outbox pattern implementation for reliable messaging (if tracked here)
- DI registration and configuration binding

### Dependency Direction
```
Domain ← Application ← Infrastructure
```
All dependencies point inward, with no circular references.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules
- **Accounts**: Receives `AccountId` from authentication; enforces that idempotency keys are unique per account.
- **Endpoints**: Queries endpoint existence via shared DbContext (or repository interface if defined as a contract). Ownership checks ensure an endpoint exists before creating a subscription.
- **Deliveries**: Creates delivery records atomically in a transaction with the Event and Outbox messages, but never executes deliveries. The Deliveries module owns delivery lifecycle (processing, retries, failure handling).
- **BuildingBlocks**: Shares exception types, unit of work interface, and in-process event dispatchers if applicable.

### Public Contracts
Exposed interfaces:
- `IEventCommand<T>` hierarchy (submit event, cancel submission)
- `ISubscriptionService` for managing subscriptions
- `IEventMatchingService` for resolving which deliveries correspond to an event

No internal repository implementations or EF Core configurations are public.

### Loose Coupling Mechanisms
- Event persistence happens in its own transaction with Outbox messages; delivery creation references the new event but does not block on other operations.
- Subscription state is independent of delivery processing (delivery state transitions do not affect subscriptions).
- Matching logic is decoupled from HTTP transport: it accepts an `EventId` and produces a list of delivery IDs.

## 5. Development Guidelines

### Organization Conventions
```
Domain/
  Event.cs
  Subscription.cs
  EventType.cs
  ValueObjects/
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
    EventMatchingService.cs
    SubscriptionService.cs
  Repositories/
    IEventRepository.cs
    ISubscriptionRepository.cs

Infrastructure/
  Persistence/
    Configurations/
      EventConfiguration.cs
      SubscriptionConfiguration.cs
  DependencyInjection.cs
```

### Separation of Concerns
- **Domain**: Entity behavior (e.g., `MarkSubmitted()`, transition guards), matching rules, idempotency enforcement logic.
- **Application**: Command handling, payload validation using FluentValidation, DTO mappings for API responses, service interfaces.
- **Infrastructure**: EF Core configurations, repository implementations, UnitOfWork integration, migration management.

### Naming Conventions
- Commands use action verbs (`SubmitEvent`, `CreateSubscription`)
- Queries are passive (`GetEventById`, `ListSubscriptions`)
- Event types follow a consistent prefix or namespace convention (e.g., `Order.*` → `order.created`, `payment.completed`)

### DI and Configuration
- Module-specific configuration binds event processing defaults (timeout, max payload size)
- Service lifetimes follow the platform pattern (scoped for repository-backed services, transient for command handlers)
- Validation settings may live in options bound to `IOptions<T>`

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence
- Pure domain logic is framework-neutral and testable without EF Core or ASP.NET Core dependencies.
- Application layer exposes contracts that Infrastructure implements.
- Infrastructure contains all persistence-specific code.

### Dependency Restrictions
- No external packages unless specifically required for the feature (e.g., message signing libraries).
- Compiles independently of delivery processing logic except via shared `AppDbContext`.
- No circular references between modules.

### Persistence Conventions
- Uses shared `AppDbContext` with tables defined in Core/Infrastructure/Persistence (`events`, `subscriptions`)
- Outbox records (if tracked here) persist in the same schema namespace
- Migrations managed centrally; module folder does not contain migration scripts

### Exception Handling and Logging
- Throws platform exceptions for domain errors (idempotency violations, payload mismatches)
- Logs with event ID, account ID, operation type using Serilog
- Never logs full payloads or sensitive identifiers beyond `EventId`

### Security Principles
- Enforce idempotency at the ingestion boundary to prevent duplicate processing
- Ownership checks occur before any subscription modification
- Payloads are persisted as raw JSON without interpretation (no schema enforcement unless explicitly required)
- Idempotency keys are scoped per account; reusing a key with a different payload is rejected

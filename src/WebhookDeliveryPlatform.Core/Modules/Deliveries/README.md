# Deliveries Module

## 1. Module Overview

The **Deliveries** module is responsible for the reliable, asynchronous delivery of webhook events to registered endpoints. It owns the entire lifecycle of a delivery—from creation when an event is ingested, through execution, retries, and final success or failure state.

This module addresses three core business concerns:
1. **Delivery Orchestration**: Creating delivery records linked to events and subscriptions.
2. **Retrying Strategy**: Implementing exponential backoff with jitter for transient failures.
3. **Lease Management**: Using database-backed leases to detect abandoned or stuck deliveries and recover them.

The scope does not include:
- Event ingestion (Events module)
- Endpoint registration (Endpoints module)
- Webhook signature verification (Endpoints module, though the delivery may carry it)
- HTTP response size limiting is a concern handled during execution, within this module

## 2. Core Responsibilities

### Delivery Lifecycle Management
- **Creation**: Create a delivery record when an event matches an enabled subscription. Initially in `Pending` state.
- **Claiming**: Atomically claim a pending delivery and transition it to `Processing` to prevent duplicate work.
- **Execution**: Perform the HTTP request to the destination, respect signing secrets (if applicable), and record the response.
- **State Transitions**:
  - `Succeeded`: Any 2xx HTTP response; final state for successful deliveries.
  - `Failed`: Non-retryable errors or maximum retry attempts exhausted.
  - `RetryScheduled`: Temporary failures (connection, DNS, timeouts, certain HTTP codes) with next attempt time scheduled via PostgreSQL.
- **Replay**: Manual replay creates a new delivery linked to the original without modifying the original's attempt history.

### Retry Logic
- **Attempt Limits**: Maximum 8 attempts including the initial attempt.
- **Backoff Strategy**: Exponential backoff with jitter; initial delay 5 seconds, max delay 3600 seconds.
- **Retry-After Headers**: Respect `Retry-After` headers when provided by the destination.
- **Error Classification**:
  - Retryable: Connection failures, DNS failures, timeouts, HTTP 429 (rate limit), HTTP 408 (request timeout), HTTP 5xx.
  - Permanent Failures: Most HTTP 4xx responses are permanent (except 429).

### Leasing and Health Checks
- **Database Leases**: Track abandoned work by setting lease expiration timestamps on `Processing` deliveries.
- **Abandoned Work Recovery**: Background scans reclaim deliveries whose leases have expired and reassigns them to free workers.
- **Worker Health**: Monitors worker readiness but does not expose infrastructure internals via health endpoints (handled at platform level).

### What Belongs Elsewhere
- **Event Ingestion**: Creating deliveries occurs during event ingestion, but the logic for persistence belongs here.
- **Endpoint Validation**: Destination URLs are validated by the Endpoints module; this module trusts that validation but performs connection checks.
- **Signing Secret Management**: The delivery carries a signing secret reference (if needed), but secret generation and storage belong to Endpoints.

## 3. Architectural Structure

The Deliveries module follows Clean Architecture:

### Domain Layer (`Domain`)
Contains pure delivery lifecycle models and rules:
- `Delivery` entity with status, attempt count, next retry time, lease expiration, destination reference
- `DeliveryAttempt` entity or collection for recording each attempt's response
- Value objects such as `DeliveryId`, `EndpointReference`
- Business rules enforcing state machine transitions (e.g., only `Pending`→`Processing`, max attempts check)

### Application Layer (`Application`)
Contains use cases and public contracts:
- Repository interfaces (`IDeliveryRepository`, `IDeliveryAttemptRepository`)
- Service interfaces for delivery operations (`IDeliveryService`)
- Command/Query handlers (claim, update status, schedule retry, create replay)
- DTOs for API responses exposing delivery summary without internal fields

### Infrastructure Layer (`Infrastructure`)
Contains persistence and operational implementations:
- EF Core entity configurations
- Repository implementations using shared `AppDbContext`
- RabbitMQ integration for distributing delivery work (if implemented here)
- Lease management logic and expired lease cleanup
- DI registration for delivery-specific services and options

### Dependency Direction
```
Domain ← Application ← Infrastructure
```
No circular dependencies; pure domain objects never reference infrastructure concerns.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules
- **Events**: Receives `EventId` during creation, but event content is opaque. The Events module does not depend on delivery processing logic.
- **Endpoints**: Queries destination URLs via shared DbContext; trusts that Endpoints validated the URL and HTTPS requirement. No direct access to endpoint entities beyond what's needed for delivery.
- **Accounts**: Enforces ownership checks when accessing delivery history; uses `AccountId` from auth context.

### Public Contracts
Exposed interfaces:
- `IDeliveryCommand<T>` hierarchy (claim, update status, replay)
- `IDeliveryQueryService` for retrieving delivery summaries and attempts
- `IRetryScheduler` for scheduling next retry attempts

No repository implementations or EF Core configurations are public outside the module.

### Loose Coupling Mechanisms
- Delivery creation is a side effect of event ingestion but does not block on delivery execution.
- HTTP execution happens in the Worker process, decoupled from the API lifecycle.
- RabbitMQ messages contain minimal metadata (delivery ID); workers read state from PostgreSQL only.
- Retries are driven by PostgreSQL scheduling, not external message queues (except work distribution).

## 5. Development Guidelines

### Organization Conventions
```
Domain/
  Delivery.cs
  DeliveryStatus.cs
  DeliveryAttempt.cs
  ValueObjects/
    RetryAfterHeader.cs
    DeliveryUrl.cs

Application/
  Commands/
    ClaimDeliveryCommand.cs
    UpdateDeliveryStatusCommand.cs
    ScheduleRetryCommand.cs
    CreateReplayCommand.cs
  Queries/
    GetDeliveryByIdQuery.cs
    GetDeliveryAttemptsQuery.cs
    GetPendingDeliveriesQuery (for worker)
  Services/
    DeliveryService.cs
    RetrySchedulerService.cs
  Repositories/
    IDeliveryRepository.cs
    IDeliveryAttemptRepository.cs

Infrastructure/
  Persistence/
    Configurations/
      DeliveryConfiguration.cs
      DeliveryAttemptConfiguration.cs
  Messaging/
    DeliveryMessage.cs (if used for RabbitMQ)
    DeliveryConsumer.cs
  DependencyInjection.cs
```

### Separation of Concerns
- **Domain**: State machine logic on `Delivery`, transition rules, attempt tracking.
- **Application**: Command handling, DTO mappings, validation using FluentValidation, service interfaces.
- **Infrastructure**: EF Core configurations, RabbitMQ consumers/producers, lease cleanup logic, connection management.

### Naming Conventions
- Status enum uses PascalCase (`Pending`, `Processing`, `Succeeded`, `RetryScheduled`, `Failed`)
- Commands are action-oriented (`ClaimDelivery`, `ScheduleRetry`)
- Attempt tracking is append-only; no rewrites to attempt history

### DI and Configuration
- Module options define delivery behavior (max attempts, retry intervals, timeouts)
- Binding configuration validates that required settings are present at startup
- Worker-specific registrations live in the Worker process; API-specific registrations live in the API

## 6. Architectural Constraints and Principles

### Clean Architecture Adherence
- Domain models are framework-neutral and testable without EF Core or messaging libraries.
- Application layer defines contracts for delivery operations; Infrastructure implements them.
- Infrastructure contains all transport-layer code (RabbitMQ, HTTP clients).

### Dependency Restrictions
- No external packages unless explicitly required by the retry strategy or connection logic.
- Compiles independently except via shared `AppDbContext`.
- No cross-references to other modules' internal implementations.

### Persistence Conventions
- Uses shared `AppDbContext` with tables defined centrally (`deliveries`, `delivery_attempts`)
- Atomic writes through UnitOfWork; no independent commits from repositories
- Soft deletes or status transitions follow the platform pattern

### Exception Handling and Logging
- Throws platform exceptions for business errors (state machine violations, ownership failures)
- Logs with delivery ID, endpoint reference, attempt number using Serilog
- Never logs response bodies beyond permitted limits; masks sensitive data

### Security Principles
- Signing secrets are referenced but never exposed in plain text; handled by Endpoints module
- Destination URLs are validated previously; connection attempts respect timeouts and limits
- Account ownership checks occur before returning delivery history or details
- Response payloads from destinations have size limits applied before logging or caching

# Architecture

## 1. Architectural Style

The application follows **Modular Monolith** and **Clean Architecture** principles.

- Business functionality is organized into independent modules within `Core`.
- Each module has three layers: `Domain`, `Application`, and `Infrastructure`.
- Dependencies point inward: `Domain` has no external dependencies, `Application` depends on `Domain`, and `Infrastructure` depends on both.
- Modules communicate through explicitly defined public application contracts and in-process events. Direct access to another module's internal implementation is prohibited.
- Shared technical abstractions belong in `BuildingBlocks`. Business-specific logic remains within its owning module.

## 2. Business Modules

The initial scope consists of four modules. Business rules are defined in `docs/ai/DOMAIN_RULES.md`.

- **Accounts:** accounts and API credentials. The API authenticates requests by validating keys through this module; authenticated requests carry an `AccountId`, and other modules enforce ownership.
- **Endpoints:** webhook destinations, signing secrets, and destination security.
- **Events:** ingestion, persistence, subscriptions, and matching.
- **Deliveries:** asynchronous delivery, retries, replay, and history.

## 3. Module Communication

Modules communicate through **direct public contracts** and **in-process application events**.

### Public Contracts

- Each module owns its entities, repositories, and persistence logic.
- Modules expose application interfaces for functionality and data required by other modules.
- Contract responses use DTOs rather than exposing internal domain entities.
- Direct access to another module's repositories, database tables, or EF Core entities is prohibited.

### In-Process Application Events

In-process application events provide lightweight communication between application components without introducing direct dependencies between their handlers and publishers.

The shared event abstractions and dispatcher are implemented in `BuildingBlocks`.

- Modules define and own their application event types and handlers.
- The dispatcher resolves registered handlers through dependency injection.
- Dispatching is asynchronous, and the publisher awaits handler execution.
- Multiple handlers execute sequentially in registration order.
- Dispatching stops if a handler fails, and the exception propagates to the publisher.
- Cancellation tokens are passed to handlers, and cancellation is checked between handler executions.
- Dispatching an event with no registered handlers completes successfully.

These application events are internal platform notifications. They are separate from customer-submitted webhook events handled by the Events module.

In-process application events are intended for lightweight, in-process application-level communication. They do not provide persistence, delivery guarantees, or independent retries. Work that must survive process failures, cross process boundaries, or support independent retries uses the Transactional Outbox and RabbitMQ instead.

## 4. Database Architecture

The application uses **PostgreSQL with EF Core Code-First**.

- All modules share one PostgreSQL database and schema.
- A single `AppDbContext` manages persistence across the application.
- `AppDbContext` and database migrations reside in Core-level `Infrastructure/Persistence`, outside individual modules.
- Each module owns its entities and EF Core entity configurations.
- Repository interfaces belong to each module's `Application` layer; implementations belong to its `Infrastructure` layer.
- All repositories use the shared `AppDbContext`.
- Modules access data owned by other modules exclusively through public application contracts.

### Transactions

Transactions are managed at the application-operation level.

- A shared `IUnitOfWork` abstraction is defined in `BuildingBlocks` and implemented by `AppDbContext`.
- Application services depend on `IUnitOfWork` rather than EF Core directly.
- Repositories stage changes but do not commit independently.
- `IUnitOfWork` initially exposes only `SaveChangesAsync`.
- A single `SaveChangesAsync` persists all staged changes atomically through EF Core's transaction support.
- Explicit transaction management is deferred until a concrete use case requires it.

## 5. API and Worker

The application runs as two independently executable processes: `Api` and `Worker`. Both reference `Core` and share the PostgreSQL database.

### API

The API handles client-facing operations:

- HTTP request handling and API key authentication.
- Account and endpoint management.
- Event ingestion and subscription management.
- Subscription matching and delivery creation.
- Delivery history and inspection.

During event ingestion, the API creates one delivery per matching enabled subscription and persists the event, deliveries, and associated Outbox messages in a single database transaction.

### Worker

The Worker handles asynchronous processing:

- Outbox message publishing.
- Webhook HTTP execution.
- Retry scheduling and execution.
- Abandoned delivery recovery.
- Delivery state and attempt updates.

The Worker does not handle client-facing HTTP operations. Neither process references the other.

## 6. Reliability and Messaging

PostgreSQL is the source of truth for events, deliveries, attempts, and retry schedules. RabbitMQ distributes asynchronous delivery work.

### Transactional Outbox

- Event ingestion persists Outbox messages in the same database transaction as the event and its associated deliveries.
- The Worker periodically polls PostgreSQL for unpublished Outbox messages.
- Messages are published to RabbitMQ and marked as published only after broker confirmation.
- Failed publishing attempts leave messages available for retry.
- Duplicate publishing is possible if the Worker crashes after publishing but before marking a message as published. Consumers must therefore be idempotent.

### Delivery Processing

- Each RabbitMQ message identifies a delivery to process.
- Workers check the delivery state before execution.
- Claiming a delivery and transitioning it to `Processing` must be atomic.
- Database-backed leases allow expired or abandoned work to be reclaimed.
- The Worker processes deliveries sequentially initially.
- Delivery state and attempt history are persisted in PostgreSQL.

RabbitMQ is not the source of truth for delivery state or retry scheduling.

## 7. Security and Operations

### Security

- API key authentication is handled by the API using the Accounts module.
- Account-level authorization is enforced by business modules.
- Webhook destinations are subject to HTTPS and SSRF protections as defined by the Endpoints module.
- Sensitive credentials and payload information must not be exposed through logs or error responses.

### Configuration and Secrets

The application uses standard .NET configuration providers.

- User Secrets for local development.
- Docker Compose environment variables for local infrastructure.
- Environment variables or a dedicated secrets manager for production.
- Secrets must never be committed to source control.
- Required configuration is validated at application startup.

### Logging

Both API and Worker use Serilog for structured logging.

- Application code uses `ILogger<T>`.
- Logs include application and environment properties.
- Console logging and `LogContext` are enabled.
- API HTTP request logging is enabled.
- Sensitive information must never be logged.

### Health Checks

Both API and Worker maintain independent health checks.

- Critical dependencies, including PostgreSQL, RabbitMQ, and Redis, are monitored.
- The API exposes HTTP health endpoints.
- Worker health is monitored independently.
- Health reporting distinguishes application availability from dependency readiness.
- Health responses must not expose sensitive infrastructure information.

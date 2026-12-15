# Architecture

## 1. Architectural Style

The application follows **Modular Monolith** and **Clean Architecture** principles.

- Business functionality is organized into independent modules within `Core`.
- Each module has three layers: `Domain`, `Application`, and `Infrastructure`.
- Dependencies point inward: `Domain` has no external dependencies, `Application` depends on `Domain`, and `Infrastructure` depends on both.
- Modules communicate through explicitly defined public application contracts and in-process events. Direct access to another module's internal implementation is prohibited.
- Shared technical abstractions belong in `BuildingBlocks`. Business-specific logic remains within its owning module.

## 2. Business Modules

The initial scope consists of four modules: `Accounts`, `Endpoints`, `Events`, and `Deliveries`.

### Accounts

**Responsibility:** Manage accounts and their API credentials.

**Business Rules:**

- Accounts are provisioned manually; public registration is not initially supported.
- Accounts have two states: `Active` and `Inactive`. New accounts are created as `Active`.
- Inactive accounts cannot authenticate, regardless of their API key status.
- Accounts cannot be deleted initially.
- An account can have multiple active API keys. Each key belongs to exactly one account.
- API keys are stored as cryptographic hashes, never as plaintext.
- API keys do not expire automatically and can be revoked independently.
- Revoked keys cannot authenticate subsequent requests.
- Rotating a key does not automatically invalidate existing keys.

**Integration:**

- The API handles HTTP authentication and uses the Accounts module to validate API keys.
- Authenticated requests carry an `AccountId`.
- Other modules enforce account ownership through their own business rules.

### Endpoints

**Responsibility:** Manage webhook destinations registered by accounts.

**Business Rules:**

- Every endpoint belongs to an account. Accounts can only manage their own endpoints.
- Each endpoint has an independent signing secret, generated at registration.
- Signing secrets are encrypted at rest and never exposed in ordinary API responses.
- HMAC-SHA256 is used to sign outgoing webhook requests.
- Production destinations must use HTTPS.
- Private, loopback, and link-local destinations are rejected.
- Destination restrictions are enforced during outgoing connections as well as registration to protect against SSRF and DNS rebinding.
- Redirects are restricted to prevent bypassing destination validation.
- Endpoints have two operational states: `Active` and `Inactive`. Inactive endpoints cannot receive new deliveries.
- Deletion uses soft deletion (`DeletedAt`) to preserve historical records.

### Events

**Responsibility:** Handle event ingestion, persistence, subscriptions, and event-to-subscription matching.

**Business Rules:**

- Events are submitted individually through authenticated API requests.
- Each event receives a platform-generated unique ID.
- Clients provide idempotency keys, unique within an account.
- Reusing an idempotency key does not create another event or its deliveries; the original event ID is returned.
- Reusing an idempotency key with a different payload is rejected.
- Event metadata includes an `eventType`.
- Payloads accept arbitrary valid JSON and are treated as opaque data.
- Subscriptions belong to individual endpoints and specify the event types they receive.
- Matching supports exact event types and a global wildcard (`*`). Namespace wildcards such as `order.*` are not initially supported.
- Subscriptions can be enabled or disabled. Disabled subscriptions do not receive new events.
- Deleting a subscription removes it from future matching.

### Deliveries

**Responsibility:** Manage reliable asynchronous webhook delivery.

**Business Rules:**

- Each matching subscription produces an independent delivery.
- Deliveries have five states: `Pending`, `Processing`, `Succeeded`, `RetryScheduled`, and `Failed`.
- Any HTTP 2xx response is considered successful.
- Connection failures, DNS failures, timeouts, HTTP 408, 429, and 5xx responses are retryable.
- Other HTTP 4xx responses are treated as permanent failures by default.
- Automatic retries use exponential backoff with jitter.
- The maximum attempt count is 8, including the initial attempt.
- The initial retry delay is 5 seconds, with a maximum delay of 3600 seconds.
- Valid `Retry-After` headers are respected.
- Retry scheduling is managed through PostgreSQL.
- Processing deliveries use database-backed leases so abandoned work can be recovered.
- Exhausted retries result in a permanently failed delivery.
- Manual replay creates a new delivery linked to the original. The original delivery and its attempt history remain unchanged.
- Delivery records and attempt histories are retained indefinitely.
- Accounts can inspect delivery status, attempts, HTTP responses, and failure information. Access must enforce account ownership.
- Response bodies and headers have size limits and must not expose sensitive information.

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

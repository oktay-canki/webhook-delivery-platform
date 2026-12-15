# Deliveries Module

## 1. Module Overview

The **Deliveries** module is responsible for the reliable, asynchronous delivery of webhook events to registered endpoints.

It owns the delivery lifecycle, from delivery record creation through execution, retries, and final success or failure.

The module addresses three core concerns:

1. **Delivery Lifecycle:** Managing delivery records, state transitions, attempts, and manual replay.
2. **Retry Strategy:** Scheduling retries using exponential backoff with jitter and handling transient failures.
3. **Lease Management:** Using database-backed leases to detect abandoned processing work and allow recovery.

The module does not own:

- Event ingestion, idempotency, or subscription matching (Events module).
- Endpoint registration and management (Endpoints module).
- Account authentication or credential management (Accounts module).
- Durable message publishing infrastructure shared with the Worker process.

Webhook HTTP execution and response handling are part of delivery processing. Destination security requirements remain enforced throughout execution.

## 2. Core Responsibilities

### Delivery Lifecycle Management

- **Creation:** Create independent delivery records for matching enabled subscriptions during event ingestion. New deliveries start in `Pending` state.
- **Claiming:** Atomically claim eligible deliveries and transition them to `Processing` to prevent concurrent processing.
- **Execution:** Perform outgoing HTTP requests using the associated event payload and endpoint information. Apply the required webhook signing behavior.
- **Attempt Tracking:** Record each execution attempt, including relevant request and response metadata, timing, and failure information.
- **State Transitions:**
  - `Pending`: Waiting for initial processing.
  - `Processing`: Currently claimed for execution.
  - `Succeeded`: A successful HTTP response was received. Any HTTP 2xx response is successful.
  - `RetryScheduled`: A retryable failure occurred and the next attempt has been scheduled.
  - `Failed`: A permanent failure occurred or the maximum attempt count was exhausted.
- **Replay:** Manual replay creates a new delivery linked to the original without modifying the original delivery or its attempt history.

### Retry Logic

- **Attempt Limits:** Maximum 8 attempts, including the initial attempt.
- **Backoff Strategy:** Exponential backoff with jitter; initial delay 5 seconds, maximum delay 3600 seconds.
- **Retry-After Headers:** Respect valid `Retry-After` headers when provided by the destination.
- **Retryable Failures:**
  - Connection failures.
  - DNS failures.
  - Request timeouts.
  - HTTP 408.
  - HTTP 429.
  - HTTP 5xx.
- **Permanent Failures:** Other HTTP 4xx responses are permanent by default.
- **Scheduling:** PostgreSQL owns retry scheduling through persisted delivery state and next-attempt timestamps.

### Leasing and Recovery

- **Database Leases:** Processing deliveries have lease expiration timestamps.
- **Atomic Claiming:** Claiming a delivery and transitioning it to `Processing` must be atomic.
- **Abandoned Work Recovery:** Expired leases allow abandoned processing work to be reclaimed.
- **Concurrency:** Lease ownership and state transitions must prevent multiple workers from concurrently executing the same valid claim.
- **Recovery:** Recovery operations must account for expired leases and preserve delivery attempt history.

### HTTP Execution and Security

- Apply configured request timeouts and response-size limits.
- Treat remote responses and endpoint information as untrusted input.
- Enforce destination security at connection time, not only during endpoint registration.
- Prevent redirects from bypassing destination validation.
- Apply the platform's webhook signing requirements using the appropriate endpoint-owned secret.
- Record response metadata without exposing sensitive information.
- Do not log unrestricted response bodies or sensitive headers.

### What Belongs Elsewhere

- **Event Ingestion:** The Events module handles incoming customer events, idempotency, and subscription matching.
- **Endpoint Management:** The Endpoints module owns destination URLs, endpoint lifecycle, and signing secret generation and storage.
- **Authentication:** The Accounts module authenticates API keys and provides account identity.
- **Message Distribution:** RabbitMQ publishing and consumption belong to the platform's messaging infrastructure and Worker composition.
- **HTTP Hosting:** The API owns client-facing HTTP request handling; the Worker owns background delivery execution.

## 3. Architectural Structure

The Deliveries module follows Clean Architecture.

### Domain Layer (`Domain`)

Contains delivery lifecycle models and business rules independently of infrastructure.

Responsibilities include:

- `Delivery` entity representing an individual webhook delivery.
- `DeliveryAttempt` entity or equivalent attempt history model.
- Delivery state and transition rules.
- Attempt count and retry eligibility rules.
- Retry scheduling invariants.
- Lease-related lifecycle invariants.
- Manual replay relationships between original and replayed deliveries.
- Value objects where justified by the domain model.

The Domain layer must not depend on EF Core, RabbitMQ, HTTP clients, or other infrastructure implementations.

### Application Layer (`Application`)

Contains delivery use cases and application interfaces.

Responsibilities include:

- Delivery creation and lifecycle orchestration.
- Delivery claiming and state transitions.
- Attempt recording.
- Retry scheduling and recovery operations.
- Manual replay workflows.
- Repository interfaces for delivery persistence.
- Public application contracts required by other modules and the Worker.
- Application-level validation and orchestration.

Application services coordinate domain behavior and infrastructure abstractions without directly depending on transport implementations.

### Infrastructure Layer (`Infrastructure`)

Implements persistence and external technical integrations required by Deliveries.

Responsibilities include:

- EF Core entity configurations.
- Repository implementations using the shared `AppDbContext`.
- Persistence of delivery records and attempt history.
- Database-backed claiming, leasing, and recovery operations.
- HTTP execution infrastructure and transport-related integrations where owned by the module.
- Messaging integration where required by the existing architecture.
- Dependency injection registration for delivery-specific services.

Infrastructure implements the abstractions defined by the inner layers.

### Dependency Direction

```text
Domain ← Application ← Infrastructure
```

The Domain layer has no dependencies on Application or Infrastructure. Application depends on Domain, and Infrastructure depends on both.

The module uses shared platform infrastructure where required, including `AppDbContext`, `IUnitOfWork`, and technical abstractions in `BuildingBlocks`.

## 4. Module Boundaries and Interactions

### Interaction with Other Modules

- **Events:** Coordinates event ingestion, subscription matching, and delivery creation. Delivery creation is performed through the appropriate Deliveries application contract. Delivery execution remains independent of the ingestion request.
- **Endpoints:** Provides endpoint information and access to signing functionality or secret material through appropriate public application contracts. Deliveries must not access endpoint repositories, EF Core entities, or tables directly.
- **Accounts:** Supplies the authenticated `AccountId` context for ownership enforcement when accessing delivery information.
- **BuildingBlocks:** Provides shared technical abstractions, including application-level infrastructure where appropriate.
- **Worker:** Uses delivery application contracts to claim and process deliveries. It does not directly implement delivery business rules.

### Public Contracts

The module exposes application-level interfaces required by external consumers.

These may include contracts for:

- Creating delivery records.
- Claiming eligible deliveries.
- Recording execution results and attempts.
- Scheduling retries.
- Recovering expired leases.
- Creating manual replays.
- Retrieving delivery information and attempt history.

Exact interface names, namespaces, and DTOs are defined by the actual implementation.

No repository implementations, EF Core configurations, or internal domain entities should be exposed outside the module.

### Loose Coupling

- Event ingestion creates delivery records but does not execute webhook HTTP requests synchronously.
- Delivery processing happens in the Worker process, independently of the API request lifecycle.
- RabbitMQ messages contain the minimum information required to identify work, such as a delivery ID.
- Workers retrieve authoritative delivery state from PostgreSQL.
- Retry scheduling is driven by PostgreSQL rather than RabbitMQ.
- Other modules interact with Deliveries through public application contracts rather than its internal persistence implementation.

## 5. Development Guidelines

### Separation of Concerns

- **Domain:** Delivery state transitions, attempt limits, retry eligibility, and lifecycle invariants.
- **Application:** Delivery use cases, orchestration, contracts, and validation.
- **Infrastructure:** EF Core configurations, repository implementations, database claiming and leasing, HTTP execution infrastructure, and messaging integrations where applicable.
- **Worker:** Background processing orchestration and process-specific dependency injection registration.
- **API:** Client-facing delivery history, inspection, and replay operations.

### Naming Conventions

- Delivery states use PascalCase: `Pending`, `Processing`, `Succeeded`, `RetryScheduled`, and `Failed`.
- Follow existing command, query, service, and repository naming conventions.
- Attempt history is append-only; existing attempt records must not be rewritten to represent subsequent executions.
- Prefer explicit names that communicate delivery lifecycle operations.

### Dependency Injection and Configuration

- Follow the existing module registration entry points and dependency injection conventions.
- Keep delivery-specific application and infrastructure registrations within the Deliveries module.
- Worker-only processing registrations belong in the Worker composition path.
- API-only delivery inspection registrations belong in the API composition path where applicable.
- Respect service lifetimes and avoid capturing scoped services in long-lived Worker services.
- Worker background services must create and dispose appropriate dependency injection scopes for independent processing operations.
- Use the existing Options Pattern and startup validation conventions for delivery-related configuration.
- Validate retry limits, timeouts, and other operational settings where appropriate.

## 6. Architectural Constraints and Principles

### Clean Architecture

- Domain models remain framework-neutral and independently testable.
- Application defines use cases and contracts; Infrastructure implements technical integrations.
- Delivery business rules must not depend on RabbitMQ, EF Core, or HTTP client implementations.
- Cross-module interactions must use public application contracts.
- Do not introduce dependencies on another module's internal implementation.

### Persistence and Transactions

- Use the shared `AppDbContext` and existing EF Core configuration patterns.
- Delivery records and attempt history are persisted in PostgreSQL.
- Repositories stage changes; they do not independently commit.
- Application operations persist changes through `IUnitOfWork.SaveChangesAsync`.
- Preserve atomicity when delivery records and corresponding Outbox messages must be persisted together.
- Delivery claiming and transition to `Processing` must be atomic.
- Use appropriate database constraints and concurrency handling to protect delivery state and lease ownership.
- PostgreSQL remains authoritative for delivery state, attempt history, and retry schedules.
- Delivery and attempt history are retained indefinitely.

### Messaging and Reliability

- RabbitMQ is used for asynchronous work distribution, not as the source of truth for delivery state.
- Outbox messages are persisted atomically with the associated business changes.
- Duplicate message publication and consumption are possible.
- Consumers must be idempotent and verify the current delivery state before processing.
- Delivery execution must account for abandoned work and expired leases.
- Exactly-once HTTP delivery cannot be guaranteed.

### Exception Handling and Logging

- Follow the platform's established exception handling conventions.
- Use `ILogger<T>` for application logging; Serilog is the configured logging provider.
- Include useful identifiers such as delivery ID and attempt number in structured logs.
- Never log signing secrets, API keys, or unrestricted sensitive payload content.
- Record remote failure information within configured response and storage limits.
- Do not expose stack traces, internal infrastructure details, or sensitive information through client-facing errors.

### Security Principles

- Signing secrets are owned and managed by the Endpoints module.
- Never persist or expose signing secrets through delivery records or ordinary delivery responses.
- Enforce destination security during outgoing connection establishment.
- Prevent redirects from bypassing SSRF protections.
- Apply request timeouts and response-size limits.
- Enforce account ownership before returning delivery history, details, or attempt information.
- Treat destination responses and payloads as untrusted input.
- Avoid exposing sensitive information through logs, error responses, or delivery inspection APIs.

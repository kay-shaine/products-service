# Products Management Service

## Overview

Products Management Service is a production-minded .NET 8 and React solution for managing product catalog data. It demonstrates clean architecture, JWT-secured APIs, EF Core persistence, validation, structured logging, automated tests, managed-secret readiness, OpenTelemetry, event-driven integration, and a small operational UI.

## Architecture

The Products backend follows Clean Architecture:

- `Products.Domain` contains entities and repository contracts.
- `Products.Application` contains DTOs, validators, mapping, interfaces, and business logic.
- `Products.Infrastructure` contains EF Core, SQL Server persistence, repositories, seeded data, JWT authentication, and outbox event publishing.
- `Products.Api` contains controllers, middleware, Swagger, startup configuration, and HTTP concerns.

Controllers remain thin and delegate product and authentication behavior to application services. Infrastructure depends inward on application and domain contracts, while API composes the system with dependency injection.

The distributed architecture is event-driven. Products owns product catalog data, Orders owns order workflow, and Payments owns payment authorization and settlement. Products writes integration events to an outbox table and publishes those events to a broker. Downstream services subscribe independently, so they do not need synchronous coupling to the Products API.

```mermaid
flowchart LR
    UI[React Frontend] --> Gateway[API Gateway / BFF]
    Gateway --> ProductsApi[Products API]
    Gateway --> OrdersApi[Orders API]
    Gateway --> PaymentsApi[Payments API]

    ProductsApi --> ProductsDb[(ProductsServiceDb)]
    OrdersApi --> OrdersDb[(Orders DB)]
    PaymentsApi --> PaymentsDb[(Payments DB)]

    ProductsApi --> Outbox[(OutboxMessages)]
    Outbox --> Publisher[Outbox Publisher]
    Publisher --> Broker[(Message Broker)]

    Broker --> OrdersWorker[Orders Consumer]
    Broker --> PaymentsWorker[Payments Consumer]
    Broker --> NotificationWorker[Notifications Consumer]

    OrdersWorker --> OrdersDb
    PaymentsWorker --> PaymentsDb
```

Current integration events:

- `products.product-created.v1`
- `products.product-updated.v1`
- `products.product-deleted.v1`
- `order.created`
- `order.status.changed`
- `payment.created`
- `payment.status.changed`

The local `LoggingEventBus` records published messages in application logs. It is intentionally behind an `IEventBus` abstraction so RabbitMQ, Azure Service Bus, Kafka, or another broker can replace it without changing product business logic.

RabbitMQ support is now implemented through `RabbitMqEventBus`. The sample `Orders.Worker` service subscribes to `products.events` and consumes product lifecycle events as a downstream microservice component. `Orders.Api` and `Payments.Api` publish their own lifecycle events when `EventBus:Provider` is set to `RabbitMQ`.

OpenTelemetry support is available for traces and metrics. The Docker Compose stack includes an OpenTelemetry Collector, and the Products API can export telemetry to any OTLP-compatible backend.

## Running Backend

```powershell
dotnet restore
dotnet ef database update --project src/Products.Infrastructure --startup-project src/Products.Api
dotnet run --project src/Products.Api
```

Swagger UI is available at the API root path shown by `dotnet run`. For the local setup used by the frontend, it is usually `http://localhost:5170/swagger`.

Run the additional service APIs:

```powershell
dotnet run --project src/Orders.Api --urls http://localhost:5180
dotnet run --project src/Payments.Api --urls http://localhost:5190
```

Additional Swagger URLs:

```text
Orders API: http://localhost:5180/swagger
Payments API: http://localhost:5190/swagger
```

The API automatically applies migrations and seeds data during startup.

The default database is SQL Server Express:

```text
Server: localhost\SQLEXPRESS
Database: ProductsServiceDb
Authentication: Windows Authentication
```

Secrets can be supplied through environment variables, .NET user secrets, or Azure Key Vault. To use Key Vault, set:

```powershell
$env:KeyVault__VaultUri = "https://<your-vault-name>.vault.azure.net/"
```

Key Vault secret names map to configuration keys by replacing `--` with `:`. For example:

```text
Jwt--Secret
ConnectionStrings--ProductsDatabase
EventBus--Password
```

## Running Event-Driven Components

Start RabbitMQ:

```powershell
docker compose up -d rabbitmq
```

RabbitMQ management UI:

```text
http://localhost:15672
Username: products
Password: products-dev-password
```

Run the Products API with RabbitMQ publishing enabled:

```powershell
$env:EventBus__Provider = "RabbitMQ"
dotnet run --project src/Products.Api
```

Run the sample Orders consumer:

```powershell
dotnet run --project src/Orders.Worker
```

Enable OpenTelemetry locally:

```powershell
$env:Observability__OpenTelemetry__Enabled = "true"
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
dotnet run --project src/Products.Api
```

Run the containerized stack:

```powershell
docker compose up --build
```

Container URLs:

```text
Frontend: http://localhost:8080
Products API: http://localhost:5170/swagger
Orders API: http://localhost:5180/swagger
Payments API: http://localhost:5190/swagger
RabbitMQ UI: http://localhost:15672
OTLP gRPC: http://localhost:4317
OTLP HTTP: http://localhost:4318
SQL Server: localhost,1433
```

## Running Frontend

```powershell
cd frontend/products-ui
npm install
npm run dev
```

Frontend API base URLs:

```text
VITE_API_BASE_URL=http://localhost:5170
VITE_ORDERS_API_BASE_URL=http://localhost:5180
VITE_PAYMENTS_API_BASE_URL=http://localhost:5190
```

Set these values if any backend service runs on a different URL.

## Running Tests

```powershell
dotnet test ProductsService.sln
```

## Authentication

Seed credentials:

```text
Username: admin
Email: admin@products.local
Password: Password123!
```

Use `POST /api/auth/login` to obtain a JWT and refresh token. In Swagger UI, click **Authorize** and enter:

```text
Bearer <token>
```

Product create, update, and delete endpoints require an `Administrator` role. Read-only product endpoints and `GET /health` are anonymous.

Authentication security includes hashed passwords, role claims, access tokens, refresh-token rotation, refresh-token hashing at rest, password reset tokens, account lockout after repeated failed logins, password-strength validation, security-stamp rotation after password changes, and audit logs for authentication/security events.

## API Endpoints

- `GET /health`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/forgot-password`
- `POST /api/auth/reset-password`
- `POST /api/auth/change-password`
- `GET /api/auth/me`
- `GET /api/audit-logs`
- `POST /api/products`
- `GET /api/products`
- `GET /api/products/search?pageNumber=1&pageSize=20&sortBy=name&sortDirection=asc`
- `GET /api/products/stats`
- `GET /api/products/{id}`
- `GET /api/products?colour=Red`
- `GET /api/products/colour/Red`
- `PUT /api/products/{id}`
- `DELETE /api/products/{id}`
- `GET /api/orders`
- `GET /api/orders/{id}`
- `POST /api/orders`
- `PATCH /api/orders/{id}/status`
- `GET /api/payments`
- `GET /api/payments/{id}`
- `POST /api/payments`
- `PATCH /api/payments/{id}/status`

## Design Decisions

- SQL Server Express keeps the local database accessible from SSMS while preserving production-like relational behavior.
- Repository contracts live in the domain layer to keep persistence implementation replaceable.
- FluentValidation centralizes input rules and returns consistent validation responses.
- JWT settings are loaded from configuration so production secrets can be supplied externally.
- Azure Key Vault can be attached as a managed secret source through `KeyVault:VaultUri`.
- Serilog provides structured console and rolling file logs for requests, responses, exceptions, and authentication failures.
- OpenTelemetry traces and metrics can be exported through OTLP.
- Integration tests use `WebApplicationFactory` with an in-memory SQLite database to validate real HTTP behavior.
- Security headers, CORS, JWT validation, application error mapping, and global rate limiting are configured centrally in the API pipeline.
- Product querying supports pagination, search, sorting, colour filtering, inventory stats, conflict detection, and full update/delete workflows.
- Product deletes are soft deletes, so normal catalog reads hide deleted records while preserving operational history.
- Audit logs capture product lifecycle events and authentication/security events, with an admin-only query API.
- Product lifecycle changes write integration events to `OutboxMessages`; a hosted outbox publisher processes pending messages for broker delivery.
- Docker Compose runs the frontend, Products API, Orders API, Payments API, SQL Server, RabbitMQ, OpenTelemetry Collector, and Orders consumer as a distributed local stack.

## Implemented Enhancements

- Managed-secret readiness through environment variables, .NET user secrets, and optional Azure Key Vault.
- RabbitMQ broker publishing through `RabbitMqEventBus`.
- OpenTelemetry tracing and metrics with OTLP export.
- Containerized backend services, frontend, SQL Server, RabbitMQ, OpenTelemetry Collector, and Orders worker.
- Frontend Orders and Payments workspaces backed by standalone APIs.

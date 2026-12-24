# CargoTrack

[![CI](https://github.com/AhmetTaha1/CargoTrack/actions/workflows/ci.yml/badge.svg?branch=develop)](https://github.com/AhmetTaha1/CargoTrack/actions/workflows/ci.yml)

A cargo tracking REST API built with ASP.NET Core.

> 🚧 **Work in progress.** The project is under active development. See the [roadmap](#roadmap) for what's done and what's next.

## Features

- Create shipments with a server-generated tracking number (`TR` + 6 digits) and initial status `Received`
- List shipments with pagination, newest first
- Get a shipment by tracking number
- Filter shipments by receiver city (case-insensitive) and status
- Update shipment details (sender and receiver city)
- Update shipment status through a dedicated endpoint
- Cancel (delete) shipments
- Public shipment tracking by tracking number, no account required
- Customer registration and login with JWT
- Role-based access for staff; staff accounts are created by an admin

### Business Rules

- The tracking number and initial status are always assigned by the server; clients cannot send them (request DTOs).
- The tracking number never changes after creation and is unique (enforced by a unique database index).
- Status follows a fixed lifecycle: `Received` → `InTransit` → `OutForDelivery` → `Delivered`
- Status can only move forward; going back or setting the same status → `409 Conflict`. Skipping steps is allowed (e.g. a courier marks a shipment `Delivered` directly).
- Status can only be changed via `PATCH .../status`, so the lifecycle rule cannot be bypassed.
- Delivered shipments cannot be updated → `409 Conflict`
- Only shipments in `Received` status can be cancelled → `409 Conflict`
- Public registration always creates a `Customer`; clients cannot choose their own role.
- Login returns the same error for an unknown email and a wrong password, so registered emails are not revealed.
- Requests are validated (required fields, length limits, valid status values) → `400 Bad Request`

## Tech Stack

**Current**
- .NET 10 / ASP.NET Core Web API (controller-based)
- Clean Architecture (Domain / Application / Infrastructure / API), service layer, repository pattern, dependency injection
- Entity Framework Core 10 (code-first, migrations) with asynchronous database access (async/await)
- PostgreSQL
- Global exception handling (`IExceptionHandler`) with `ProblemDetails` responses and logging (`ILogger`)
- JWT bearer authentication, role-based authorization and password hashing (`PasswordHasher`)
- Docker and Docker Compose
- xUnit and Moq unit tests, GitHub Actions CI
- OpenAPI document generation
- Scalar API reference UI

**Planned**
- Redis, RabbitMQ, SignalR
- React frontend

## Project Structure

```
CargoTrack.Domain           Entities and enums (Shipment, ShipmentStatus, User, UserRole). No dependencies.
CargoTrack.Application      Business logic: services, DTOs, exceptions, interfaces (repositories, password hashing, tokens)
CargoTrack.Infrastructure   EF Core DbContext, migrations, repositories, password hashing, JWT creation
CargoTrack                  ASP.NET Core API: controllers, DI setup (Program.cs), configuration
CargoTrack.Tests            xUnit unit tests for the services (repositories mocked with Moq)
```

Dependencies point inward: `API → Application → Domain`, `Infrastructure → Application`. The Application layer never references EF Core or PostgreSQL directly; it depends on repository interfaces that Infrastructure implements.

## API Endpoints

### Shipments

| Method | Endpoint | Access | Description | Responses |
|---|---|---|---|---|
| `GET` | `/api/shipments/{trackingNumber}` | Public | Returns a shipment by tracking number | `200`, `404` |
| `GET` | `/api/shipments` | Staff | Returns a page of shipments, optionally filtered | `200`, `400` |
| `PATCH` | `/api/shipments/{trackingNumber}/status` | Staff | Moves the shipment forward in its lifecycle | `204`, `400`, `404`, `409` |
| `POST` | `/api/shipments` | Branch, Admin | Creates a shipment | `201` + `Location` header, `400` |
| `PUT` | `/api/shipments/{trackingNumber}` | Branch, Admin | Updates sender and receiver city | `204`, `400`, `404`, `409` |
| `DELETE` | `/api/shipments/{trackingNumber}` | Branch, Admin | Cancels a shipment | `204`, `404`, `409` |

`GET /api/shipments` accepts these query parameters, for example `/api/shipments?city=Van&status=InTransit&page=2`:

| Parameter | Default | Description |
|---|---|---|
| `page` | `1` | Page number |
| `pageSize` | `20` | Items per page (max 100) |
| `city` | – | Receiver city |
| `status` | – | `Received`, `InTransit`, `OutForDelivery` or `Delivered` |

The response contains `items`, `page`, `pageSize`, `totalCount` and `totalPages`.

### Authentication

| Method | Endpoint | Access | Description | Responses |
|---|---|---|---|---|
| `POST` | `/api/auth/register` | Public | Creates a customer account | `201`, `400`, `409` |
| `POST` | `/api/auth/login` | Public | Returns a JWT | `200`, `400`, `401` |
| `POST` | `/api/auth/users` | Admin | Creates a user with a given role | `201`, `400`, `409` |

**Staff** = `Courier`, `BranchStaff`, `BranchManager`, `Admin`. **Branch** = `BranchStaff`, `BranchManager`.

Protected endpoints expect an `Authorization: Bearer <token>` header. A missing or invalid token returns `401 Unauthorized`; a valid token without the required role returns `403 Forbidden`.

## Error Handling

Business rules throw domain-level exceptions from the Application layer (`NotFoundException`, `ConflictException`, `UnauthorizedException`). A single global exception handler in the API layer maps them to HTTP responses, so controllers contain no try/catch blocks.

| Exception | Response |
|---|---|
| `NotFoundException` | `404 Not Found` |
| `ConflictException` | `409 Conflict` |
| `UnauthorizedException` | `401 Unauthorized` |
| Any other exception | `500 Internal Server Error` (logged; internal details are not returned) |

Errors are returned in the standard `ProblemDetails` format:

```json
{
  "title": "İşlem yapılamadı",
  "status": 409,
  "detail": "Durum InTransit → Received olarak değiştirilemez. Sadece ileri gidilebilir."
}
```

Validation errors (`400 Bad Request`) are produced automatically by `[ApiController]` before the request reaches the controller.

## Getting Started

### With Docker (recommended)

**Prerequisites:** [Docker Desktop](https://www.docker.com/products/docker-desktop/)

```bash
git clone https://github.com/AhmetTaha1/CargoTrack.git
cd CargoTrack
docker compose up --build
```

This starts the API and a PostgreSQL database. The database schema is created automatically on startup.

- API: `http://localhost:5080`
- Interactive API reference (Scalar): `http://localhost:5080/scalar`

Stop with `docker compose down`. Data is kept in a Docker volume; `docker compose down -v` deletes it.

### Without Docker

**Prerequisites:** [.NET 10 SDK](https://dotnet.microsoft.com/download) and [PostgreSQL](https://www.postgresql.org/download/)

Set your database connection in `CargoTrack/appsettings.Development.json` (`ConnectionStrings:DefaultConnection`), then run:

```bash
dotnet run --project CargoTrack
```

Pending migrations are applied on startup. The API runs at `http://localhost:5009` (Scalar: `http://localhost:5009/scalar`).

### Running the tests

```bash
dotnet test CargoTrack.slnx
```

The unit tests cover the business rules in `ShipmentService` and `AuthService`: status lifecycle, cancellation and update rules, tracking number generation, email normalization, role assignment, password hashing and login errors. Repositories, password hashing and token creation are mocked with Moq, so the tests need no database and run in milliseconds. GitHub Actions builds the solution and runs the tests on every push and pull request to `develop` and `main`.

### Initial admin user

On first start, an admin user is created from the `SeedAdmin` section of `appsettings.Development.json`. The `SeedAdmin` and `Jwt` values in that file and the database password in `compose.yaml` are for local development only; use your own secrets in any other environment.

## Roadmap

- [x] Shipment query endpoints (list, get by tracking number)
- [x] Create, update and delete shipments with proper HTTP status codes
- [x] DTOs and request validation
- [x] Persistence with Entity Framework Core and PostgreSQL
- [x] Service layer and Clean Architecture (layered projects, repository pattern)
- [x] Asynchronous request handling with async/await across all layers
- [x] Global error handling and logging
- [x] JWT authentication with roles (Customer, Courier, Branch Staff, Branch Manager, Admin)
- [x] Shipment status workflow with business rules
- [x] Pagination and filtering
- [ ] Redis caching for tracking queries
- [ ] RabbitMQ events on shipment status changes
- [ ] Real-time tracking updates with SignalR
- [ ] Background service to detect stalled shipments
- [ ] LLM-powered customer assistant using tool calling
- [x] Unit tests (xUnit, Moq)
- [ ] React frontend (tracking page, branch panel, courier view, assistant chat)
- [x] Docker Compose setup (API, PostgreSQL)
- [x] CI with GitHub Actions

## Development Workflow

This project follows **Git Flow**: features are developed on `feature/*` branches, merged into `develop` through pull requests, and released to `main`.

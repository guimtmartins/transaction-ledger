# Transaction Ledger API

A financial transaction ledger built with **CQRS + Event Sourcing** on .NET 10.

Designed as a portfolio project to demonstrate production-grade architectural patterns commonly required in financial and healthcare systems in Australia (APRA compliance, audit trails).

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                        HTTP Request                         │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                       Ledger.API                            │
│  Controller  →  MediatR  →  Exception Middleware            │
│  (thin layer — no business logic)                           │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                    Ledger.Application                       │
│                                                             │
│  ┌──────────────────────────┐  ┌──────────────────────────┐ │
│  │         COMMANDS         │  │         QUERIES          │ │
│  │  CreateAccount           │  │  GetAccount              │ │
│  │  Deposit                 │  │  GetTransactionHistory   │ │
│  │  Withdraw                │  │  ListAccounts            │ │
│  │  Transfer                │  │                          │ │
│  └──────────────────────────┘  └──────────────────────────┘ │
│                                                             │
│  Pipeline: LoggingBehavior → ValidationBehavior → Handler   │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                      Ledger.Domain                          │
│                                                             │
│  Account (Aggregate Root)                                   │
│  Money (Value Object)                                       │
│  Domain Events: AccountCreated, MoneyDeposited, etc.        │
│  IAccountRepository (interface — no infrastructure dep.)    │
└──────────────────────────┬──────────────────────────────────┘
                           │
┌──────────────────────────▼──────────────────────────────────┐
│                   Ledger.Infrastructure                     │
│                                                             │
│  ┌──────────────────────────┐  ┌──────────────────────────┐ │
│  │       Event Store        │  │       Read Model         │ │
│  │  stored_events table     │  │   accounts table         │ │
│  │  (append-only, jsonb)    │  │  (denormalized proj.)    │ │
│  └──────────────────────────┘  └──────────────────────────┘ │
│                                                             │
│  PostgreSQL via Entity Framework Core                       │
└─────────────────────────────────────────────────────────────┘
```

### Key Design Decisions

| Decision | Rationale |
|---|---|
| **Commands never return aggregates** | DTOs only — prevents leaking domain state to the API layer |
| **Event Store is append-only** | No UPDATE/DELETE on `stored_events` — immutable audit trail |
| **`IEventStoreRepository` in Application** | Application has zero direct dependency on Infrastructure |
| **Two tables, one purpose each** | `stored_events` = source of truth; `accounts` = query performance |
| **Money as Value Object** | Prevents currency mixing and negative amounts at the domain level |

---

## Stack

| Layer | Technology |
|---|---|
| Framework | .NET 10 / ASP.NET Core |
| CQRS Bus | MediatR 12 |
| Validation | FluentValidation 11 |
| ORM | Entity Framework Core 9 |
| Database | PostgreSQL 16 |
| Logging | Serilog |
| Unit Tests | xUnit + FluentAssertions + NSubstitute |
| Integration Tests | xUnit + Testcontainers + WebApplicationFactory |

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### Option 1 — Run with Docker Compose (recommended)

```bash
docker-compose up --build
```

API available at: `http://localhost:8080/swagger`

### Option 2 — Run locally

**1. Start PostgreSQL:**
```bash
docker-compose up postgres -d
```

**2. Run the API:**
```bash
dotnet run --project src/Ledger.API
```

API available at: `http://localhost:5084/swagger`

> The database is migrated automatically on first startup.

---

## API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/accounts` | List accounts (paginated, filter by `?ownerId=`) |
| `POST` | `/api/accounts` | Open a new account |
| `GET` | `/api/accounts/{id}` | Get account balance and details |
| `POST` | `/api/accounts/{id}/deposit` | Deposit funds |
| `POST` | `/api/accounts/{id}/withdraw` | Withdraw funds (422 if insufficient) |
| `POST` | `/api/accounts/{id}/transfer` | Transfer between accounts |
| `GET` | `/api/accounts/{id}/transactions` | **Full audit trail** (paginated) |
| `GET` | `/health` | Health check (DB connectivity) |
| `GET` | `/health/ready` | Readiness check |

### Example flow

```bash
# 1. Open an account
POST /api/accounts
{ "ownerId": "user-1", "ownerName": "John Doe", "currency": "AUD" }

# 2. Deposit
POST /api/accounts/{id}/deposit
{ "amount": 1000, "description": "Paycheck", "initiatedByUserId": "user-1" }

# 3. Withdraw (try 9999 to see overdraft protection → 422)
POST /api/accounts/{id}/withdraw
{ "amount": 200, "description": "Groceries", "initiatedByUserId": "user-1" }

# 4. See the full immutable audit trail
GET /api/accounts/{id}/transactions
```

---

## Running Tests

```bash
# Unit tests (no external dependencies)
dotnet test tests/Ledger.UnitTests

# Integration tests (requires Docker — spins up a real PostgreSQL via Testcontainers)
dotnet test tests/Ledger.IntegrationTests
```

**Test coverage:**

| Suite | Tests | What's covered |
|---|---|---|
| Unit | 31 | Domain rules, Money VO, Account aggregate, Command handler wiring |
| Integration | 10 | Full HTTP → Domain → PostgreSQL stack with a real database |

---

## Event Store

The `stored_events` table is the heart of Event Sourcing. Every state change is an immutable row:

```sql
SELECT event_type, event_data, version, occurred_at, initiated_by_user_id
FROM stored_events
WHERE stream_id = '<account-id>'
ORDER BY version;
```

```json
{ "eventType": "AccountCreatedEvent",  "version": 1, "initiatedByUserId": "user-1" }
{ "eventType": "MoneyDepositedEvent",  "version": 2, "initiatedByUserId": "user-1" }
{ "eventType": "MoneyWithdrawnEvent",  "version": 3, "initiatedByUserId": "user-1" }
{ "eventType": "TransferInitiatedEvent","version": 4, "initiatedByUserId": "user-1" }
```

This audit trail satisfies regulatory requirements (APRA CPS 234, ASIC record-keeping obligations) — every transaction is traceable to a user, timestamped, and immutable.

---

## Project Structure

```
src/
  Ledger.API/               → Controllers, Middleware, Program.cs
  Ledger.Application/       → Commands, Queries, Handlers, Validators, DTOs
  Ledger.Domain/            → Aggregates, Value Objects, Domain Events
  Ledger.Infrastructure/    → EF Core, PostgreSQL, Event Store, Repositories
tests/
  Ledger.UnitTests/         → Domain and Application unit tests
  Ledger.IntegrationTests/  → Full-stack tests with Testcontainers
```

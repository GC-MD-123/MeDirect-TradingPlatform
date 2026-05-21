# Trading Platform

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Running the project

'docker compose up --build' or run through VS 2026

This starts five services and waits for each to be healthy before starting the next:

| Service | Port |
|---|---|
| Trading API | http://localhost:8080 |
| PostgreSQL | 5432 |
| Redis | 6379 |
| Kafka | 9092 |
| Trade Consumer | — |

On first start the API runs EF Core migrations automatically, creating and seeding the database.

## Swagger UI

Open **http://localhost:8080/swagger** to explore and call all endpoints interactively.

## Authentication

The API uses JWT Bearer authentication. There is a `/dev/token` endpoint which issues signed tokens for testing.
Role can be set to admin or client.

### Generate a token

**Client** (can place and view their own trades, browse instruments):
```
POST http://localhost:8080/dev/token?clientId=22fde50a-1088-4571-8a71-5a4af398d5df&role=client
```

**Admin** (can view all trades, manage instruments):
```
POST http://localhost:8080/dev/token?clientId=22fde50a-1088-4571-8a71-5a4af398d5df&role=admin
```

Both return:
```json
{ "token": "eyJ..." }
```
Add that token to Swagger

## Endpoints

### Trades

| Method | Path | Role | Description |
|---|---|---|---|
| `POST` | `/api/v1/trades` | `client` | Execute a trade |
| `GET` | `/api/v1/trades` | `client`, `admin` | List trades (clients see only their own; admins see all) |
| `GET` | `/api/v1/trades/{id}` | `client`, `admin` | Get a trade by ID (clients cannot access trades they do not own) |

**Execute trade — request body:**
```json
{
  "symbol": "EURUSD",
  "side": "Buy",
  "quantity": 100000,
  "price": 1.0850,
  "currency": "USD",
  "assetClass": "FX"
}
```

Valid values for `side`: `Buy`, `Sell`  
Valid values for `assetClass`: `FX`, `Equity`, `Crypto`, `FixedIncome`, `Commodity`

The `symbol` must be a supported instrument for the given asset class. Submitting an unrecognised symbol returns `422 Unprocessable Entity`.

Trade execution is idempotent — repeating the same request with the same `X-Correlation-ID` header returns the original result without creating a duplicate trade.

### Instruments

| Method | Path | Role | Description |
|---|---|---|---|
| `GET` | `/api/v1/instruments` | `client`, `admin` | List all active instruments |
| `POST` | `/api/v1/instruments` | `admin` | Add a new instrument |
| `DELETE` | `/api/v1/instruments/{id}` | `admin` | Deactivate an instrument (soft delete) |

**Seeded instruments:**

| Symbol | Asset class |
|---|---|
| EURUSD, GBPUSD, USDJPY, USDCHF, AUDUSD | FX |
| AAPL, MSFT, GOOGL, AMZN, TSLA | Equity |
| BTCUSD, ETHUSD | Crypto |
| US10Y, US2Y, BUND10Y | Fixed Income |
| XAUUSD, XAGUSD, WTIUSD | Commodity |

### Health

| Method | Path | Description |
|---|---|---|
| `GET` | `/health/live` | Liveness — returns 200 if the process is running |
| `GET` | `/health/ready` | Readiness — returns 200 when PostgreSQL and Redis are reachable |

## Running tests

'dotnet test TradingPlatformTests' or run through IDE.

## Architecture notes

- **CQRS** — reads (`TradeQueryService`, `InstrumentQueryService`) use a no-tracking read context; writes use a separate `TradingDbContext`.
- **Idempotency** — each request carries a `X-Correlation-ID` header. The service stores a hash of the request body alongside the response; replays return the stored result.
- **Outbox pattern** — trades are persisted alongside an `OutboxEvent` in the same transaction. A background `OutboxProcessor` publishes events to Kafka, guaranteeing at-least-once delivery without distributed transactions.
- **Distributed locking** — Redis locks prevent duplicate trade execution under concurrent retries.
- **Role-based access** — three policies: `ClientOnly` (trade execution), `ClientsAndAbove` (read access), `AdminOnly` (instrument management).

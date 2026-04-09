# Transaction Ingestion Service

A minimal .NET 8 service that ingests transaction data from external providers via webhooks, ensures idempotency, and produces structured derived analytics.

## Explanation

This service implements a `POST /webhooks/transactions` endpoint that receives transaction data from external providers. When a transaction arrives:

1. **Idempotency Check**: The service checks if the transaction ID already exists in PostgreSQL before processing, preventing duplicate records
2. **Data Storage**: Valid transactions are stored in the `Transactions` table with external ID, amount, currency, and timestamp
3. **Derived Computation**: Two derived analytics are computed and stored:
   - **Tax Amount**: 10% of the transaction amount
   - **Category**: "HighValue" for transactions >$1000, "Standard" otherwise
4. **Atomic Writes**: Both transaction and analytics are saved in a single database transaction via `SaveChangesAsync()`
5. **Error Handling**: Database failures return 500 status codes with structured logging

The endpoint is exposed via Swagger UI at `/swagger` for easy testing and documentation.

## Assumptions

1. **External ID Uniqueness**: The external provider guarantees unique transaction IDs, allowing us to use `ExternalId` as the idempotency key
2. **Tax Rate**: A flat 10% tax rate is applied (can be externalized to configuration if needed)
3. **Single Currency**: No currency conversion is performed; amounts are stored as-is in the provided currency

## Decision Justifications

### Decision 1: Minimal Endpoints Architecture (No Controllers)
**Chosen**: Used Minimal APIs with direct endpoint mapping in `Program.cs`  
**Rationale**: For a single-endpoint service, controllers add unnecessary boilerplate. Minimal APIs provide better readability, less indirection, and align with the "avoid over-engineering" constraint. The entire service logic fits cleanly in ~50 lines while maintaining testability through separation of concerns.

### Decision 2: Application-Level Idempotency Check + DB Unique Index
**Chosen**: Implemented both a pre-insert check (`AnyAsync`) AND a database-level unique constraint on `ExternalId`  
**Rationale**: The application-level check provides fast rejection of duplicates with a clear 409 Conflict response. The database unique index acts as a safety net for race conditions where two identical requests arrive simultaneously. This defense-in-depth approach ensures data integrity without requiring distributed locks or Redis, keeping the solution minimal.

## Rejected Alternative

### Rejected: CQRS Pattern with Separate Command/Query Models
**Why Rejected**: While CQRS provides clear separation for complex domains, it introduces significant boilerplate (command handlers, DTOs, mediators) for a simple ingestion workflow. The challenge explicitly states "keep the solution minimal" and "avoid over-engineering." The current approach handles the single write operation directly in the endpoint, which is more appropriate for this scope. CQRS would be justified if we had complex read models, multiple write operations, or event sourcing requirements.

## Failure Scenario

### Database Connection Failure During High Load
**Scenario**: PostgreSQL becomes unavailable or connection pool is exhausted during peak transaction volume.

**Impact**: The service returns 500 Internal Server Error. Transactions are not lost (the provider should retry on non-2xx responses), but there's no local buffering or retry mechanism.

**Mitigation Strategies** (not implemented to keep minimal):
- Add Polly retry policies with exponential backoff for transient failures
- Implement a local queue (e.g., Channel<T>) to buffer transactions during outages
- Use PostgreSQL connection pooling with PgBouncer for better connection management
- Add health checks (`/health`) for monitoring and load balancer integration

**Current Behavior**: The try-catch block in the endpoint logs the error and returns 500, allowing the external provider to detect failure and retry. Structured logging ensures operational visibility.

## Database Schema

### Transactions Table
| Column       | Type      | Constraints        | Description                |
|-------------|-----------|--------------------|----------------------------|
| Id          | int       | PK, Identity       | Internal primary key       |
| ExternalId  | uuid      | NOT NULL, Unique   | Idempotency key from provider |
| Amount      | decimal   | NOT NULL           | Transaction amount         |
| Currency    | text      | NOT NULL           | ISO currency code          |
| Timestamp   | timestamp | NOT NULL           | Processing time (UTC)      |

### DerivedAnalytics Table
| Column       | Type      | Constraints        | Description                |
|-------------|-----------|--------------------|----------------------------|
| Id          | int       | PK, Identity       | Internal primary key       |
| ExternalId  | uuid      | NOT NULL           | FK to Transaction          |
| TaxAmount   | decimal   | NOT NULL           | Computed tax (10%)         |
| Category    | text      | NOT NULL           | HighValue or Standard      |

## Running the Service

### Prerequisites
- .NET 8 SDK
- PostgreSQL 12+

### Setup
```bash
# 1. Update connection string in appsettings.json
# 2. Apply database migrations
dotnet ef database update

# 3. Run the service
dotnet run

# 4. Access Swagger UI
# http://localhost:5000/swagger
```

### Testing the Endpoint
```bash
curl -X POST https://localhost:5001/webhooks/transactions \
  -H "Content-Type: application/json" \
  -d '{
    "transactionId": "a3f8b2c1-4d5e-6f7a-8b9c-0d1e2f3a4b5c",
    "amount": 1500.00,
    "currency": "USD"
  }'
```

## Project Structure
```
TransactionIngestor/
├── Program.cs                 # Minimal API endpoint + DI setup
├── Data/
│   └── AppDbContext.cs        # EF Core DbContext + unique index
├── Models/
│   ├── TransactionRecord.cs   # Transaction entity
│   └── DerivedAnalytic.cs     # Derived computation entity
├── Dtos/
│   └── TransactionRequest.cs  # Incoming webhook DTO
├── Migrations/                # EF Core migrations
└── TransactionIngestor.Tests/ # Test project
```

## Technologies
- **.NET 8** with Minimal APIs
- **Entity Framework Core** with Npgsql
- **PostgreSQL** for persistent storage
- **Swagger/OpenAPI** for API documentation
- **Serilog-style structured logging** via built-in ILogger

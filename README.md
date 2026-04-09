# Transaction Ingestion Service

A minimal .NET 8 Web API for processing external transaction webhooks.

## Setup & Running
1. Update `ConnectionStrings:DefaultConnection` in `appsettings.json`.
2. Run `dotnet ef database update` to apply migrations.
3. Use the Swagger UI at `/swagger` to test the endpoint.

## Project Documentation
**Explanation:** This service provides a reliable sink for transaction data, utilizing Minimal APIs for performance and EF Core for persistence. It ensures data integrity through idempotency checks and atomic database writes.

**Assumptions:**
1. `TransactionId` from the provider is a unique, persistent GUID.
2. The external provider handles its own retries if it receives a 500 error.
3. Currency amounts are provided in a standard decimal format.

**Decision Justification:**
1. **Minimal APIs:** Chosen to reduce boilerplate and focus on the logic, adhering to the "Avoid over-engineering" constraint.
2. **Structured Logging:** Integrated ILogger to provide an audit trail for transaction lifecycle and duplicate detection.

**Rejected Alternative:**
- **External Message Queue:** Rejected RabbitMQ/Service Bus to keep infrastructure requirements low and maintain a zero-dependency local setup.

**Failure Scenario:**
- **Database Connectivity:** If the DB is unreachable, the system returns a 500 status. In a production environment, I would suggest a Dead Letter Queue (DLQ) approach for later retry.
using Microsoft.EntityFrameworkCore;
using TransactionIngestor.Data;
using TransactionIngestor.Dtos;
using TransactionIngestor.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();



var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();


app.MapPost("/webhooks/transactions", async (TransactionRequest request, AppDbContext db, ILogger<Program> logger) =>
{
    logger.LogInformation("Webhook received for Transaction ID: {Id}", request.TransactionId);
    // Idempotency check
    if (await db.Transactions.AnyAsync(t => t.ExternalId == request.TransactionId))
    {
        logger.LogWarning("Duplicate transaction ignored: {Id}", request.TransactionId);
        return Results.Conflict("Duplicate detected.");
    }
    try
    {
        // 2. Map and Store
        var txn = new TransactionRecord
        {
            ExternalId = request.TransactionId,
            Amount = request.Amount,
            Currency = request.Currency,
            Timestamp = DateTime.UtcNow
        };

        // 3. Derived Computation
        var tax = request.Amount * 0.10m;
        var analytic = new DerivedAnalytic
        {
            ExternalId = request.TransactionId,
            TaxAmount = tax,
            Category = request.Amount > 1000 ? "HighValue" : "Standard"
        };

        db.Transactions.Add(txn);
        db.DerivedAnalytics.Add(analytic);

        await db.SaveChangesAsync();

        logger.LogInformation("Successfully processed transaction {Id}. Tax applied: {Tax}", request.TransactionId, tax);

        return Results.Ok(new { Status = "Processed Successfully", Id = request.TransactionId });
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Critical failure processing transaction {Id}", request.TransactionId);
        return Results.StatusCode(500);
    }
}).WithName("PostWebhookTransaction") // Standard for internal naming/link generation
.WithOpenApi(operation => new(operation)
{
    Summary = "Ingest external transaction data",
    Description = "Receives transaction webhooks, ensures idempotency, and calculates derived values."
})
.Produces(StatusCodes.Status200OK)
.Produces(StatusCodes.Status409Conflict)
.Produces(StatusCodes.Status500InternalServerError);

app.Run();


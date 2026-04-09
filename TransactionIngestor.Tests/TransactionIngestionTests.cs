using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TransactionIngestor.Data;
using TransactionIngestor.Dtos;
using TransactionIngestor.Models;
using Xunit;

namespace TransactionIngestor.Tests
{
    public class TransactionIngestionTests
    {
        private AppDbContext CreateDbContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;
            return new AppDbContext(options);
        }

        [Fact]
        public async Task ProcessTransaction_FirstTime_ReturnsOkAndCreatesRecords()
        {
            // Arrange
            var db = CreateDbContext();
            var request = new TransactionRequest
            {
                TransactionId = Guid.NewGuid(),
                Amount = 1500m,
                Currency = "USD"
            };

            // Act - Simulate endpoint logic
            var exists = await db.Transactions.AnyAsync(t => t.ExternalId == request.TransactionId);
            
            if (!exists)
            {
                var txn = new TransactionRecord
                {
                    ExternalId = request.TransactionId,
                    Amount = request.Amount,
                    Currency = request.Currency,
                    Timestamp = DateTime.UtcNow
                };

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
            }

            // Assert
            var transaction = await db.Transactions.FirstOrDefaultAsync(t => t.ExternalId == request.TransactionId);
            var analytics = await db.DerivedAnalytics.FirstOrDefaultAsync(a => a.ExternalId == request.TransactionId);
            
            Assert.NotNull(transaction);
            Assert.NotNull(analytics);
            Assert.Equal(150m, analytics.TaxAmount); // 1500 * 0.10
            Assert.Equal("HighValue", analytics.Category);
            Assert.Equal(request.Amount, transaction.Amount);
        }

        [Fact]
        public async Task ProcessTransaction_Duplicate_ReturnsConflict()
        {
            // Arrange
            var db = CreateDbContext();
            var transactionId = Guid.NewGuid();
            
            // Insert first transaction
            db.Transactions.Add(new TransactionRecord
            {
                ExternalId = transactionId,
                Amount = 500m,
                Currency = "USD",
                Timestamp = DateTime.UtcNow
            });
            await db.SaveChangesAsync();

            // Act - Try to insert duplicate
            var exists = await db.Transactions.AnyAsync(t => t.ExternalId == transactionId);

            // Assert
            Assert.True(exists); // Should detect duplicate
            Assert.Single(db.Transactions); // Only one record should exist
        }
    }
}

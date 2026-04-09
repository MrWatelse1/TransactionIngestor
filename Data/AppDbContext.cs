using Microsoft.EntityFrameworkCore;
using TransactionIngestor.Models;

namespace TransactionIngestor.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<TransactionRecord> Transactions => Set<TransactionRecord>();
        public DbSet<DerivedAnalytic> DerivedAnalytics => Set<DerivedAnalytic>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TransactionRecord>().HasIndex(t => t.ExternalId).IsUnique();
        }
    }
}

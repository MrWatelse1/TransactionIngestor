namespace TransactionIngestor.Models
{
    public class TransactionRecord
    {
        public int Id { get; set; }
        public Guid ExternalId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}

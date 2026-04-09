namespace TransactionIngestor.Models
{
    public class DerivedAnalytic
    {
        public int Id { get; set; }
        public Guid ExternalId { get; set; }
        public decimal TaxAmount { get; set; }
        public string Category { get; set; } = string.Empty;
    }
}

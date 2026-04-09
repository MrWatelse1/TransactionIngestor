namespace TransactionIngestor.Dtos
{
    public class TransactionRequest
    {
        public Guid TransactionId { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
    }
}

namespace TradingPlatform.Domain
{
    public class IdempotencyRecord
    {
        public Guid CorrelationId { get; set; }
        public string RequestHash { get; set; } = string.Empty;
        public string ResponseBody { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}

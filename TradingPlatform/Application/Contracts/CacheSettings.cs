namespace TradingPlatform.Application.Contracts
{
    public class CacheSettings
    {
        public int IdempotencyTtlMinutes { get; set; } = 10;
    }
}

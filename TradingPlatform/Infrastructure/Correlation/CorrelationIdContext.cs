namespace TradingPlatform.Infrastructure.Correlation
{
    public interface ICorrelationIdContext
    {
        Guid CorrelationId { get; }
    }

    public class CorrelationIdContext : ICorrelationIdContext
    {
        public Guid CorrelationId { get; set; }
    }
}

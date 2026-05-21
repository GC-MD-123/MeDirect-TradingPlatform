namespace TradingPlatform.Application.Exceptions
{
    public class IdempotencyConflictException(Guid correlationId)
        : Exception($"Request body does not match the original request for correlation ID '{correlationId}'. The same idempotency key cannot be reused with a different payload.")
    {
        public Guid CorrelationId { get; } = correlationId;
    }
}

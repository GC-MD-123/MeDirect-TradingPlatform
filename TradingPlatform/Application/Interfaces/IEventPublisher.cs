namespace TradingPlatform.Application.Interfaces
{
    public interface IEventPublisher
    {
        Task PublishAsync(string topic, string eventType, string payload);
    }
}

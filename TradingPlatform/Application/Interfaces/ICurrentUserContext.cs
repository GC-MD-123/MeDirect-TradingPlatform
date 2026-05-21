namespace TradingPlatform.Application.Interfaces
{
    public interface ICurrentUserContext
    {
        string ClientId { get; }

        bool IsAdmin { get; }
    }
}

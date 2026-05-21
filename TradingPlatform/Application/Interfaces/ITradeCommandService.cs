using TradingPlatform.Application.Contracts;

namespace TradingPlatform.Application.Interfaces
{
    public interface ITradeCommandService
    {
        Task<TradeResult> ExecuteTradeAsync(ExecuteTradeRequest request);
    }
}

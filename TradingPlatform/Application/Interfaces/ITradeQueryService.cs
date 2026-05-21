using TradingPlatform.Application.Contracts;

namespace TradingPlatform.Application.Interfaces
{
    public interface ITradeQueryService
    {
        Task<TradeResult?> GetByIdAsync(Guid id);
        Task<PagedResult<TradeResult>> GetAllAsync(PaginationParams pagination);
    }
}

using TradingPlatform.Domain;

namespace TradingPlatform.Application.Interfaces
{
    public interface IInstrumentQueryService
    {
        Task<bool> IsValidAsync(string symbol, AssetClass assetClass, CancellationToken ct = default);
        Task<IReadOnlyList<Instrument>> GetAllAsync(CancellationToken ct = default);
    }
}

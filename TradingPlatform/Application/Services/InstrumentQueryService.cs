using Microsoft.EntityFrameworkCore;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatform.Application.Services
{
    public class InstrumentQueryService(ReadOnlyTradingDbContext db) : IInstrumentQueryService
    {
        public Task<bool> IsValidAsync(string symbol, AssetClass assetClass, CancellationToken ct = default) =>
            db.Instruments.AnyAsync(
                i => i.Symbol == symbol.ToUpperInvariant()
                  && i.AssetClass == assetClass
                  && i.IsActive,
                ct);

        public async Task<IReadOnlyList<Instrument>> GetAllAsync(CancellationToken ct = default) =>
            await db.Instruments
                .Where(i => i.IsActive)
                .OrderBy(i => i.AssetClass).ThenBy(i => i.Symbol)
                .ToListAsync(ct);
    }
}

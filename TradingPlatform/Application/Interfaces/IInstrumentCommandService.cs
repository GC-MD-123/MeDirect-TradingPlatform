using TradingPlatform.Application.Contracts;
using TradingPlatform.Domain;

namespace TradingPlatform.Application.Interfaces
{
    public interface IInstrumentCommandService
    {
        Task<Instrument> AddAsync(AddInstrumentRequest request, CancellationToken ct = default);
        Task<bool> DeactivateAsync(int id, CancellationToken ct = default);
    }
}

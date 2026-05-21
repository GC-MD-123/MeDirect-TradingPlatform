using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Exceptions;
using TradingPlatform.Application.Interfaces;
using TradingPlatform.Domain;
using TradingPlatform.Infrastructure.Database;

namespace TradingPlatform.Application.Services
{
    public class InstrumentCommandService(
        TradingDbContext db,
        IValidator<AddInstrumentRequest> validator) : IInstrumentCommandService
    {
        public async Task<Instrument> AddAsync(AddInstrumentRequest request, CancellationToken ct = default)
        {
            var validation = validator.Validate(request);
            if (!validation.IsValid)
            {
                var errors = validation.Errors.Select(e => e.ErrorMessage).ToList();
                throw new ValidationException<Instrument>(errors);
            }

            var instrument = new Instrument
            {
                Symbol      = request.Symbol.ToUpperInvariant(),
                AssetClass  = request.AssetClass,
                Description = request.Description,
                IsActive    = true
            };
            db.Instruments.Add(instrument);
            await db.SaveChangesAsync(ct);
            return instrument;
        }

        public async Task<bool> DeactivateAsync(int id, CancellationToken ct = default)
        {
            var instrument = await db.Instruments
                .FirstOrDefaultAsync(i => i.Id == id && i.IsActive, ct);
            if (instrument is null) return false;

            instrument.IsActive = false;
            await db.SaveChangesAsync(ct);
            return true;
        }
    }
}

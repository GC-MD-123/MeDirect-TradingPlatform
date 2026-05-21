using Microsoft.EntityFrameworkCore;
using TradingPlatform.Domain;

namespace TradingPlatform.Infrastructure.Database
{
    public class ReadOnlyTradingDbContext(DbContextOptions<ReadOnlyTradingDbContext> options) : DbContext(options)
    {
        public DbSet<Trade> Trades => Set<Trade>();
        public DbSet<Instrument> Instruments => Set<Instrument>();

        public override int SaveChanges() =>
            throw new InvalidOperationException("Read-only context does not support writes.");

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Read-only context does not support writes.");
    }
}

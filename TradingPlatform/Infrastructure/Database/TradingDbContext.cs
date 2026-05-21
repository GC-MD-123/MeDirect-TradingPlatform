using TradingPlatform.Domain;
using Microsoft.EntityFrameworkCore;

namespace TradingPlatform.Infrastructure.Database
{
    public class TradingDbContext(DbContextOptions<TradingDbContext> options) : DbContext(options)
    {
        public DbSet<Trade> Trades => Set<Trade>();
        public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
        public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
        public DbSet<Instrument> Instruments => Set<Instrument>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Trade>(b =>
            {
                b.HasIndex(t => t.CorrelationId).IsUnique();
                b.Property(t => t.Quantity).HasPrecision(18, 8);
                b.Property(t => t.Price).HasPrecision(18, 8);
                b.Property(t => t.Notional).HasPrecision(18, 8);
            });

            modelBuilder.Entity<IdempotencyRecord>()
                .HasKey(r => r.CorrelationId);

            modelBuilder.Entity<OutboxEvent>()
                .HasIndex(e => e.ProcessedAt);

            modelBuilder.Entity<Instrument>(b =>
            {
                b.HasIndex(i => new { i.Symbol, i.AssetClass }).IsUnique();
                b.Property(i => i.Symbol).HasMaxLength(20);
            });

            modelBuilder.Entity<Instrument>().HasData(
                new Instrument { Id = 1,  Symbol = "EURUSD",  AssetClass = AssetClass.FX,          Description = "Euro / US Dollar" },
                new Instrument { Id = 2,  Symbol = "GBPUSD",  AssetClass = AssetClass.FX,          Description = "British Pound / US Dollar" },
                new Instrument { Id = 3,  Symbol = "USDJPY",  AssetClass = AssetClass.FX,          Description = "US Dollar / Japanese Yen" },
                new Instrument { Id = 4,  Symbol = "USDCHF",  AssetClass = AssetClass.FX,          Description = "US Dollar / Swiss Franc" },
                new Instrument { Id = 5,  Symbol = "AUDUSD",  AssetClass = AssetClass.FX,          Description = "Australian Dollar / US Dollar" },
                new Instrument { Id = 6,  Symbol = "AAPL",    AssetClass = AssetClass.Equity,      Description = "Apple Inc." },
                new Instrument { Id = 7,  Symbol = "MSFT",    AssetClass = AssetClass.Equity,      Description = "Microsoft Corp." },
                new Instrument { Id = 8,  Symbol = "GOOGL",   AssetClass = AssetClass.Equity,      Description = "Alphabet Inc." },
                new Instrument { Id = 9,  Symbol = "AMZN",    AssetClass = AssetClass.Equity,      Description = "Amazon.com Inc." },
                new Instrument { Id = 10, Symbol = "TSLA",    AssetClass = AssetClass.Equity,      Description = "Tesla Inc." },
                new Instrument { Id = 11, Symbol = "BTCUSD",  AssetClass = AssetClass.Crypto,      Description = "Bitcoin / US Dollar" },
                new Instrument { Id = 12, Symbol = "ETHUSD",  AssetClass = AssetClass.Crypto,      Description = "Ethereum / US Dollar" },
                new Instrument { Id = 13, Symbol = "US10Y",   AssetClass = AssetClass.FixedIncome, Description = "US 10-Year Treasury" },
                new Instrument { Id = 14, Symbol = "US2Y",    AssetClass = AssetClass.FixedIncome, Description = "US 2-Year Treasury" },
                new Instrument { Id = 15, Symbol = "BUND10Y", AssetClass = AssetClass.FixedIncome, Description = "German 10-Year Bund" },
                new Instrument { Id = 16, Symbol = "XAUUSD",  AssetClass = AssetClass.Commodity,   Description = "Gold / US Dollar" },
                new Instrument { Id = 17, Symbol = "XAGUSD",  AssetClass = AssetClass.Commodity,   Description = "Silver / US Dollar" },
                new Instrument { Id = 18, Symbol = "WTIUSD",  AssetClass = AssetClass.Commodity,   Description = "WTI Crude Oil / US Dollar" }
            );
        }
    }
}

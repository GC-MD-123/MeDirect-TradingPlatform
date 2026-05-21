using TradingPlatform.Domain;

namespace TradingPlatform.Application.Contracts
{
    public record AddInstrumentRequest
    {
        public string Symbol      { get; init; } = string.Empty;
        public AssetClass AssetClass { get; init; }
        public string Description { get; init; } = string.Empty;
    }
}

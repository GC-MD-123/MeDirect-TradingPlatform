using TradingPlatform.Domain;

namespace TradingPlatform.Application.Contracts
{
    public record ExecuteTradeRequest(decimal Quantity, decimal Price)
    {
        public string Symbol    { get; init; } = string.Empty;
        public TradeSide Side   { get; init; }
        public string Currency  { get; init; } = string.Empty;
        public AssetClass AssetClass { get; init; }
    }
}

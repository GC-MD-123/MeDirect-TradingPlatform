using TradingPlatform.Domain;

namespace TradingPlatform.Application.Contracts
{
    public class TradeResult
    {
        public string TradeId { get; set; } = string.Empty;
        public string ResponseCode { get; set; } = string.Empty;
        public string ResponseNotes { get; set; } = string.Empty;
        public string Symbol { get; set; } = string.Empty;
        public string AssetClass { get; set; } = string.Empty;
        public string Side { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal Notional { get; set; }
        public string ClientId { get; set; } = string.Empty;
        public DateTime ExecutedAt { get; set; }
        public DateTime SettlementDate { get; set; }

        public static TradeResult FromEntity(Trade trade) => new()
        {
            TradeId        = trade.Id.ToString(),
            ResponseCode   = trade.Status.ToString().ToUpperInvariant(),
            ResponseNotes  = $"{trade.Side} {trade.Symbol} {trade.Quantity} @ {trade.Price} {trade.Currency}",
            Symbol         = trade.Symbol,
            AssetClass     = trade.AssetClass.ToString(),
            Side           = trade.Side.ToString(),
            Quantity       = trade.Quantity,
            Price          = trade.Price,
            Currency       = trade.Currency,
            Notional       = trade.Notional,
            ClientId       = trade.ClientId,
            ExecutedAt     = trade.ExecutedAt,
            SettlementDate = trade.SettlementDate,
        };
    }
}

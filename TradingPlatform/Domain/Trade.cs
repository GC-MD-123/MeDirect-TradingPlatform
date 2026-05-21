namespace TradingPlatform.Domain
{
    public class Trade
    {
        public Guid Id { get; set; }
        public Guid CorrelationId { get; set; }

        public string Symbol { get; set; } = string.Empty;
        public AssetClass AssetClass { get; set; }

        public TradeSide Side { get; set; }
        public decimal Quantity { get; set; }
        public decimal Price { get; set; }
        public string Currency { get; set; } = string.Empty;
        public decimal Notional { get; set; }

        public string ClientId { get; set; } = string.Empty;

        public TradeStatus Status { get; set; }
        public DateTime ExecutedAt { get; set; }
        public DateTime SettlementDate { get; set; }
    }

    public enum TradeSide { Buy, Sell }

    public enum AssetClass { FX, Equity, Crypto, FixedIncome, Commodity }

    public enum TradeStatus { Executed, Failed }
}

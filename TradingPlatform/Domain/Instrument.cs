namespace TradingPlatform.Domain
{
    public class Instrument
    {
        public int Id { get; set; }
        public string Symbol { get; init; } = string.Empty;
        public AssetClass AssetClass { get; init; }
        public string Description { get; init; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}

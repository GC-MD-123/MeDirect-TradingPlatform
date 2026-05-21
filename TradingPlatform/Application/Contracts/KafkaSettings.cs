namespace TradingPlatform.Application.Contracts
{
    public class KafkaSettings
    {
        public string BootstrapServers { get; set; } = "localhost:9092";
        public string TradesTopic      { get; set; } = "trades.executed";
        public string GroupId          { get; set; } = "trade-consumer";
    }
}

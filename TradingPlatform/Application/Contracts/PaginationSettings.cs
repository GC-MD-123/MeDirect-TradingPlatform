namespace TradingPlatform.Application.Contracts
{
    public class PaginationSettings
    {
        public int DefaultPageSize { get; set; } = 20;
        public int MaxPageSize { get; set; } = 100;
    }
}

using TradingPlatform.Application.Contracts;

namespace TradingPlatform.Extensions
{
    public static class PaginationExtensions
    {
        public static PaginationParams GetPaginationParams(this HttpRequest request, PaginationSettings settings)
        {
            if (!int.TryParse(request.Query["pageNumber"], out var pageNumber))
            {
                pageNumber = 1;
            }

            if (!int.TryParse(request.Query["pageSize"], out var pageSize) || pageSize <= 0)
            {
                pageSize = settings.DefaultPageSize;
            }

            return new PaginationParams
            {
                PageNumber = Math.Max(1, pageNumber),
                PageSize = Math.Clamp(pageSize, 1, settings.MaxPageSize)
            };
        }
    }
}

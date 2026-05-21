using System.Linq.Expressions;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Application.Interfaces;

namespace TradingPlatform.Extensions
{
    public static class QueryableExtensions
    {
        public static IQueryable<T> ApplyPagination<T>(this IQueryable<T> query, PaginationParams pagination)
        {
            return query
                .Skip((pagination.PageNumber - 1) * pagination.PageSize)
                .Take(pagination.PageSize);
        }
        
        public static IQueryable<T> ApplyClientFilter<T>(
            this IQueryable<T> query,
            ICurrentUserContext context,
            Expression<Func<T, string>> clientIdSelector)
        {
            if (context.IsAdmin) return query;

            var body = Expression.Equal(
                clientIdSelector.Body,
                Expression.Constant(context.ClientId));

            var predicate = Expression.Lambda<Func<T, bool>>(body, clientIdSelector.Parameters[0]);
            return query.Where(predicate);
        }
    }
}

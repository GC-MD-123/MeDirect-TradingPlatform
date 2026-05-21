using TradingPlatform.Application.Interfaces;

namespace TradingPlatform.Extensions
{
    public static class CurrentUserContextExtensions
    {
        /// <summary>
        /// Returns true when the current caller may access a resource owned by <paramref name="ownerId"/>.
        /// Admins may access any resource; clients may only access their own.
        /// </summary>
        public static bool CanAccess(this ICurrentUserContext context, string ownerId) =>
            context.IsAdmin || context.ClientId == ownerId;
    }
}

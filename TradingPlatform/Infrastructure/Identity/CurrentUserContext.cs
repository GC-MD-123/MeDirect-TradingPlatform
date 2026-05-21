using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using TradingPlatform.Application.Interfaces;

namespace TradingPlatform.Infrastructure.Identity
{
    public class CurrentUserContext(IHttpContextAccessor httpContextAccessor) : ICurrentUserContext
    {
        private ClaimsPrincipal User =>
            httpContextAccessor.HttpContext?.User ?? new ClaimsPrincipal();

        public string ClientId =>
            User.FindFirstValue("clientId") ?? string.Empty;

        public bool IsAdmin =>
            User.FindFirstValue("role") == "admin";
    }
}

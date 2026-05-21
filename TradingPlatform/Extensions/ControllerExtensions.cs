using Microsoft.AspNetCore.Mvc;

namespace TradingPlatform.Extensions
{
    public static class ControllerExtensions
    {
        public static ActionResult<T> OkOrNotFound<T>(this ControllerBase controller, T? value) where T : class =>
            value is null ? controller.NotFound() : controller.Ok(value);
    }
}

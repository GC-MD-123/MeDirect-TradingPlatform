using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;
using TradingPlatform.Infrastructure.Correlation;

namespace TradingPlatform.Filters
{
    public class ActionLoggingFilter(ILogger<ActionLoggingFilter> logger, ICorrelationIdContext correlationIdContext) : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var correlationId = correlationIdContext.CorrelationId;
            var method = context.HttpContext.Request.Method;
            var path = context.HttpContext.Request.Path;
            var controller = context.RouteData.Values["controller"];
            var action = context.RouteData.Values["action"];

            logger.LogInformation(
                "Request {CorrelationId} {Method} {Path} | {Controller}.{Action} | Args: {@Args}",
                correlationId, method, path, controller, action, context.ActionArguments);

            var sw = Stopwatch.StartNew();
            var executedContext = await next();
            sw.Stop();

            if (executedContext.Exception is not null && !executedContext.ExceptionHandled)
            {
                logger.LogError(
                    executedContext.Exception,
                    "Response {CorrelationId} {Method} {Path} | Unhandled exception after {ElapsedMs}ms",
                    correlationId, method, path, sw.ElapsedMilliseconds);
                return;
            }

            var statusCode = executedContext.Result switch
            {
                ObjectResult obj => obj.StatusCode ?? 200,
                StatusCodeResult sc => sc.StatusCode,
                _ => 200
            };

            logger.LogInformation(
                "Response {CorrelationId} {Method} {Path} | {StatusCode} | {ElapsedMs}ms",
                correlationId, method, path, statusCode, sw.ElapsedMilliseconds);
        }
    }
}

using TradingPlatform.Infrastructure.Correlation;

namespace TradingPlatform.Middleware
{
    public class CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        private const string HeaderName = "X-Correlation-ID";

        public async Task InvokeAsync(HttpContext context, CorrelationIdContext correlationIdContext)
        {
            var correlationId = context.Request.Headers.TryGetValue(HeaderName, out var raw)
                && Guid.TryParse(raw, out var parsed)
                    ? parsed
                    : Guid.NewGuid();

            correlationIdContext.CorrelationId = correlationId;
            context.Response.Headers[HeaderName] = correlationId.ToString();

            using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
            {
                await next(context);
            }
        }
    }
}

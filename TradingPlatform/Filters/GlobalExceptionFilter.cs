using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TradingPlatform.Application.Exceptions;
using TradingPlatform.Infrastructure.Correlation;

namespace TradingPlatform.Filters
{
    public class GlobalExceptionFilter(
        ILogger<GlobalExceptionFilter> logger,
        ICorrelationIdContext correlationIdContext) : IExceptionFilter
    {
        public void OnException(ExceptionContext context)
        {
            var correlationId = correlationIdContext.CorrelationId;

            context.Result = context.Exception switch
            {
                ValidationException ex => new UnprocessableEntityObjectResult(
                    new { entity = ex.Entity, errors = ex.Errors, correlationId }),

                IdempotencyConflictException ex => new ConflictObjectResult(
                    new { error = ex.Message, correlationId = ex.CorrelationId }),

                _ => null
            };

            if (context.Result is not null)
            {
                logger.LogWarning("Handled {ExceptionType} - CorrelationId: {CorrelationId} - Message: {Message}",
                    context.Exception.GetType().Name, correlationId, context.Exception.Message);
                context.ExceptionHandled = true;
            }
        }
    }
}

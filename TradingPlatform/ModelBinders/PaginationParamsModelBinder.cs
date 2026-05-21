using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Options;
using TradingPlatform.Application.Contracts;
using TradingPlatform.Extensions;

namespace TradingPlatform.ModelBinders
{
    public class PaginationParamsModelBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext bindingContext)
        {
            var settings = bindingContext.HttpContext.RequestServices
                .GetRequiredService<IOptions<PaginationSettings>>().Value;

            var pagination = bindingContext.HttpContext.Request.GetPaginationParams(settings);

            bindingContext.Result = ModelBindingResult.Success(pagination);
            return Task.CompletedTask;
        }
    }

    public class PaginationParamsModelBinderProvider : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext context)
        {
            if (context.Metadata.ModelType == typeof(PaginationParams))
                return new PaginationParamsModelBinder();

            return null;
        }
    }
}

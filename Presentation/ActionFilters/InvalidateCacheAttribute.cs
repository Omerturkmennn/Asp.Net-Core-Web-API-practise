using Marvin.Cache.Headers;
using Marvin.Cache.Headers.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Presentation.ActionFilters
{
    // Validation cache (ETag) için: kitap eklenince / güncellenince / silinince
    // Marvin'in hafızada tuttuğu eski ETag'leri siler.
    // Bu yapılmazsa, güncellemeden sonra istemci eski ETag'i (If-None-Match) gönderdiğinde
    // sunucu yine "304 Not Modified" der ve istemci eski veriyi göstermeye devam eder.
    public class InvalidateCacheAttribute : IAsyncActionFilter
    {
        private readonly IStoreKeyAccessor _storeKeyAccessor;
        private readonly IValidatorValueInvalidator _validatorValueInvalidator;

        public InvalidateCacheAttribute(IStoreKeyAccessor storeKeyAccessor,
            IValidatorValueInvalidator validatorValueInvalidator)
        {
            _storeKeyAccessor = storeKeyAccessor;
            _validatorValueInvalidator = validatorValueInvalidator;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var executedContext = await next();

            // Action çalışmadıysa veya hata fırlattıysa (ör. kitap bulunamadı) veri değişmemiştir.
            if (executedContext.Canceled ||
                (executedContext.Exception is not null && !executedContext.ExceptionHandled))
                return;

            // "/api/books/5" -> "/api/books"
            // Böylece hem tek kitabın (/api/books/5) hem de listenin (/api/books?...) ETag'leri silinir.
            var segments = context.HttpContext.Request.Path.Value?
                .Split('/', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
            var resourceRoot = "/" + string.Join('/', segments.Take(2));

            var keys = await _storeKeyAccessor.FindByKeyPart(resourceRoot.ToLowerInvariant());

            // Marvin middleware'i cevap gönderildikten sonra işaretlenen kayıtları siler.
            await _validatorValueInvalidator.MarkForInvalidation(keys);
        }
    }
}

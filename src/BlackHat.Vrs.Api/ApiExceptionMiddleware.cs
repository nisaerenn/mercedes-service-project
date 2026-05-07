using BlackHat.Vrs.Application;

namespace BlackHat.Vrs.Api;

// ApiExceptionMiddleware, API içinde oluşan hataları standart JSON cevap formatına dönüştürür.
// Business, validation ve beklenmeyen hataların tek yerden ele alınmasını sağlar.
public sealed class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    // Request pipeline sırasında oluşan exceptionları yakalar ve uygun HTTP status koduyla cevaplar.
    // AppException türevlerinde servis katmanı mesajlarını güvenli biçimde döndürür.
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            context.Response.StatusCode = ex.StatusCode;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse(false, ex.Message, ex.Errors));
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled API exception");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new ApiErrorResponse(false, "Beklenmeyen bir hata olustu.", Array.Empty<string>()));
        }
    }
}

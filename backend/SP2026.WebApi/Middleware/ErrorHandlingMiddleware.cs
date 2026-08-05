using SP2026.Business.Exceptions;
using SP2026.Business.Exceptions.TokenExceptions;

namespace SP2026.WebApi.Middleware
{
    public class ErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ErrorHandlingMiddleware> _logger;

        public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (BusinessException ex)
            {
                _logger.LogWarning(ex, "Business Error");
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = ex.Message
                });
            }
            catch (InvalidTokenException ex)
            {
                _logger.LogWarning(ex, "Invalid Token Error");
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = ex.Message
                });
            }
            catch (InvalidRefreshTokenTypeException ex)
            {
                _logger.LogWarning(ex, "Invalid Refresh Token Type Error");
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = ex.Message
                });
            }
            catch (NotFoundException ex)
            {
                _logger.LogWarning(ex, "Not Found");
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = ex.Message
                });
            }
            catch (ForbiddenException ex)
            {
                _logger.LogWarning(ex, "Forbidden");
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = ex.Message
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled Exception");
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsJsonAsync(new
                {
                    context.Response.StatusCode,
                    Message = "An unexpected error occurred. Please contact your administrator."
                });
            }

        }

    }
}

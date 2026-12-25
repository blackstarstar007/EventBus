using DotNetCore.EventBus.Infrastructure.Exceptions;
using DotNetCore.EventBus.Infrastructure.Results;
using Microsoft.AspNetCore.Diagnostics;

namespace DotNetCore.EventBus.Infrastructure.Handler;

public class BusinessExceptionHandler : IExceptionHandler
{
    private readonly ILogger<BusinessExceptionHandler> _logger;

    public BusinessExceptionHandler(ILogger<BusinessExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, System.Exception exception, CancellationToken cancellationToken)
    {
        if (exception is BusinessException businessException)
        {
            var exceptionCode = businessException.ExceptionCode;
            var msg = businessException.Message;
            var statusCode = businessException.StatusCode;

            var result = new ResultData();
            result.SetCodeMsg(exceptionCode, msg);

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(result, cancellationToken);

            _logger.LogError("BusinessException ExceptionCode {ExceptionCode}, Message {Message}, StatusCode {StatusCode}",
                exceptionCode, msg, statusCode);

            return true;
        }

        return false;
    }
}

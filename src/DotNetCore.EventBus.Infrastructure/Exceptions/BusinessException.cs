using System;
namespace DotNetCore.EventBus.Infrastructure.Exceptions;

public class BusinessException : Exception
{
    public string ExceptionCode { get; set; }

    public int StatusCode { get; set; } = 500;

    public BusinessException(string message)
        : base(message)
    {
        
    }

    public BusinessException(string exceptionCode, string message)
        : base(message)
    {
        ExceptionCode = exceptionCode;
    }

    public BusinessException(string exceptionCode, string message, int statusCode)
        : base(message)
    {
        ExceptionCode = exceptionCode;
        StatusCode = statusCode;
    }
}

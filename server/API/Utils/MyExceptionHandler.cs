using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace API.Utils;

public class MyExceptionHandler(
    ILogger<MyExceptionHandler> logger,
    IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var statusCode = exception is ValidationException
            ? StatusCodes.Status400BadRequest
            : StatusCodes.Status500InternalServerError;

        logger.LogError(exception, "Request failed: {Path}", httpContext.Request.Path);

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode == 400 || environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected server error occurred",
                Detail = environment.IsDevelopment()
                    ? exception.ToString()
                    : null
            },
            cancellationToken);

        return true;
    }
}
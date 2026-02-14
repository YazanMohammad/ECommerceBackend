using System.Net;
using ECommerceBackend.Application.Common;
using FluentValidation;

namespace ECommerceBackend.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, response) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.FailResponse("Validation failed.",
                    validationEx.Errors.Select(e => e.ErrorMessage).ToList())),

            BadRequestException badRequestEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.FailResponse(badRequestEx.Message)),

            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                ApiResponse<object>.FailResponse(notFoundEx.Message)),

            UnauthorizedAccessException unauthorizedEx => (
                HttpStatusCode.Unauthorized,
                ApiResponse<object>.FailResponse(unauthorizedEx.Message)),

            InvalidOperationException invalidOpEx => (
                HttpStatusCode.BadRequest,
                ApiResponse<object>.FailResponse(invalidOpEx.Message)),

            KeyNotFoundException keyNotFoundEx => (
                HttpStatusCode.NotFound,
                ApiResponse<object>.FailResponse(keyNotFoundEx.Message)),

            _ => (
                HttpStatusCode.InternalServerError,
                ApiResponse<object>.FailResponse("An unexpected error occurred."))
        };

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Unhandled exception occurred");
        else
            _logger.LogWarning(exception, "Handled exception: {Message}", exception.Message);

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsJsonAsync(response);
    }
}

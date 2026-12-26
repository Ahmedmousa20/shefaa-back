using System.Net;
using System.Text.Json;
using Sehatak.Core.Exceptions;
using Sehatak.Core.Models.SharedModels.Response;

namespace Sehatak.Api.Middlewares;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(RequestDelegate next, ILogger<GlobalExceptionHandlingMiddleware> logger)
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
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, messageKey, message) = exception switch
        {
            BusinessValidationException bve => (HttpStatusCode.BadRequest, "COMMON.VALIDATION_ERROR", bve.Message),
            NotFoundException nfe => (HttpStatusCode.NotFound, "COMMON.NOT_FOUND", nfe.Message),
            ConflictException ce => (HttpStatusCode.Conflict, "COMMON.CONFLICT", ce.Message),
            UnauthorizedException ue => (HttpStatusCode.Unauthorized, "AUTH.UNAUTHORIZED", ue.Message),
            CustomException ce => ((HttpStatusCode)ce.StatusCode, "COMMON.ERROR", ce.Message),
            _ => (HttpStatusCode.InternalServerError, "COMMON.INTERNAL_ERROR", "An unexpected error occurred.")
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var response = ApiResponse<string>.Fail(messageKey, message);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return context.Response.WriteAsync(json);
    }
}

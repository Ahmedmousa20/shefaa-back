using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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
            // A refused request isn't a fault, and its message may name a patient or an email
            if (ex is CustomException)
                _logger.LogInformation("{Method} {Path} refused: {Type}",
                    context.Request.Method, context.Request.Path, ex.GetType().Name);
            else
                _logger.LogError(ex, "Unhandled exception");

            if (!context.Response.HasStarted) await HandleExceptionAsync(context, ex);
        }
    }

    private static string DefaultKey(CustomException exception) => exception switch
    {
        BusinessValidationException => "COMMON.VALIDATION_ERROR",
        NotFoundException => "COMMON.NOT_FOUND",
        ConflictException => "COMMON.CONFLICT",
        UnauthorizedException => "AUTH.UNAUTHORIZED",
        _ => "COMMON.ERROR"
    };

    private static (HttpStatusCode, string, string) FromDatabase(PostgresException exception) => exception.SqlState switch
    {
        PostgresErrorCodes.UniqueViolation when exception.ConstraintName == "ux_appointments_reserved_slot" =>
            (HttpStatusCode.Conflict, "BOOKING.SLOT_TAKEN", "This time has just been booked. Choose another one."),
        PostgresErrorCodes.UniqueViolation =>
            (HttpStatusCode.Conflict, "COMMON.ALREADY_EXISTS", "This record already exists."),
        PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation =>
            (HttpStatusCode.Conflict, "COMMON.IN_USE", "This record is linked to others."),
        _ => (HttpStatusCode.InternalServerError, "COMMON.INTERNAL_ERROR", "An unexpected error occurred.")
    };

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, messageKey, message) = exception switch
        {
            CustomException ce => ((HttpStatusCode)ce.StatusCode, ce.MessageKey ?? DefaultKey(ce), ce.Message),
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "AUTH.UNAUTHORIZED", "Unauthorized access."),
            DbUpdateConcurrencyException => (HttpStatusCode.Conflict, "COMMON.CHANGED_BY_OTHERS",
                "Someone else changed this record. Reload it and try again."),
            DbUpdateException { InnerException: PostgresException pg } => FromDatabase(pg),
            _ => (HttpStatusCode.InternalServerError, "COMMON.INTERNAL_ERROR", "An unexpected error occurred.")
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        // The screen shows who is with the doctor
        var details = exception is PatientInExamException inExam
            ? new Dictionary<string, string[]> { ["patientName"] = [inExam.PatientName] }
            : null;

        var response = ApiResponse<string>.Fail(messageKey, message, details);
        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        return context.Response.WriteAsync(json);
    }
}

using System.Diagnostics;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace HospedajeVargas.Api.Middleware;

public sealed class ProblemDetailsMiddleware(RequestDelegate next, ILogger<ProblemDetailsMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var correlation = Guid.TryParse(context.Request.Headers["X-Correlation-ID"], out var supplied) && supplied != Guid.Empty
            ? supplied : Guid.NewGuid();
        context.Response.Headers["X-Correlation-ID"] = correlation.ToString("D");
        context.Items["CorrelationId"] = correlation;
        try
        {
            await next(context);
            if (context.Response.StatusCode >= 400 && !context.Response.HasStarted && context.Response.ContentLength is null)
                await WriteAsync(context, context.Response.StatusCode, correlation);
        }
        catch (Exception exception) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
        {
            var status = exception switch
            {
                BadHttpRequestException => 400,
                RequestValidationException => 400,
                UnauthorizedAccessException => 403,
                DbUpdateConcurrencyException => 409,
                DbUpdateException { InnerException: NpgsqlException } => 503,
                NpgsqlException => 503,
                TimeoutException => 503,
                _ => 500
            };
            logger.LogError("Error técnico controlado {ErrorCategory} {StatusCode} {CorrelationId}", exception.GetType().Name, status, correlation);
            context.Response.Clear();
            context.Response.Headers["X-Correlation-ID"] = correlation.ToString("D");
                await WriteAsync(context, status, correlation, exception is RequestValidationException);
        }
        finally
        {
            logger.LogInformation("Solicitud finalizada {StatusCode} {CorrelationId}", context.Response.StatusCode, correlation);
        }
    }

    private static async Task WriteAsync(HttpContext context, int status, Guid correlation, bool validation = false)
    {
        var (code, title, detail) = status switch
        {
            400 => ("VALIDATION_ERROR", "Datos no válidos", "Revisa los datos enviados."),
            401 => ("AUTHENTICATION_REQUIRED", "Autenticación requerida", "Inicia sesión para continuar."),
            403 => ("FORBIDDEN", "Acceso denegado", "No tienes permiso para esta operación."),
            404 => ("RESOURCE_NOT_FOUND", "Recurso no encontrado", "El recurso no está disponible."),
            409 => ("VERSION_CONFLICT", "Conflicto de versión", "Consulta nuevamente el recurso."),
            413 => ("PAYLOAD_TOO_LARGE", "Contenido demasiado grande", "Reduce el tamaño del contenido."),
            415 => ("UNSUPPORTED_MEDIA_TYPE", "Formato no admitido", "Revisa el formato enviado."),
            422 => ("BUSINESS_VALIDATION", "Datos no válidos", "Revisa los datos enviados."),
            429 => ("RATE_LIMITED", "Demasiadas solicitudes", "Inténtalo nuevamente más tarde."),
            503 => ("TEMPORARILY_UNAVAILABLE", "Servicio no disponible", "Inténtalo nuevamente más tarde."),
            >= 400 and < 500 => ("INVALID_REQUEST", "Solicitud no válida", "Revisa la solicitud."),
            _ => ("INTERNAL_ERROR", "Error interno", "No se pudo completar la operación.")
        };
        if (context.Items["ProblemCode"] is string specificCode)
        {
            code = specificCode;
            if (specificCode == "INVALID_CREDENTIALS") { title = "Credenciales no válidas"; detail = "No se pudo iniciar sesión."; }
            if (specificCode == "DUPLICATE_RESOURCE") { title = "Conflicto"; detail = "No se pudo completar la operación."; }
            if (specificCode == "CSRF_INVALID") { title = "Solicitud no válida"; detail = "Renueva el token de seguridad."; }
        }
        context.Response.StatusCode = status;
        context.Response.Headers.CacheControl = "no-store";
        context.Response.ContentType = "application/problem+json";
        var response = new Dictionary<string, object>
        {
            ["type"] = "urn:hv:problem:" + code.ToLowerInvariant().Replace('_', '-'),
            ["title"] = title, ["status"] = status, ["detail"] = detail,
            ["instance"] = "urn:hv:request:" + correlation.ToString("D"),
            ["code"] = code, ["traceId"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier,
            ["correlationId"] = correlation.ToString("D")
        };
        if (validation) response["errors"] = new Dictionary<string, string[]> { ["request"] = ["Revisa los datos enviados."] };
        await JsonSerializer.SerializeAsync(context.Response.Body, response, cancellationToken: context.RequestAborted);
    }
}

public sealed class RequestValidationException : Exception;

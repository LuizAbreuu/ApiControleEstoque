using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StockManager.Domain.Exceptions;

namespace StockManager.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            if (context.Response.HasStarted)
            {
                _logger.LogError(ex, "Exceção após o início da resposta; não é possível formatar o erro.");
                throw;
            }

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        HttpStatusCode statusCode;
        string message;
        string code;
        object? details = null;

        switch (exception)
        {
            case ValidationException validationException:
                statusCode = HttpStatusCode.BadRequest;
                message = "Um ou mais campos são inválidos.";
                code = "VALIDATION_ERROR";
                details = validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
                break;
            case BusinessException or DomainException:
                statusCode = HttpStatusCode.BadRequest;
                message = exception.Message;
                code = "BUSINESS_ERROR";
                break;
            case NotFoundException:
                statusCode = HttpStatusCode.NotFound;
                message = exception.Message;
                code = "NOT_FOUND";
                break;
            case ConflictException:
                statusCode = HttpStatusCode.Conflict;
                message = exception.Message;
                code = "CONFLICT";
                break;
            case UnauthorizedAccessException:
                statusCode = HttpStatusCode.Unauthorized;
                message = "Acesso negado.";
                code = "UNAUTHORIZED";
                break;
            default:
                statusCode = HttpStatusCode.InternalServerError;
                code = "INTERNAL_ERROR";
                // Nunca devolve stack trace ao cliente: ele vai só para o log, identificado pelo TraceId.
                message = "Ocorreu um erro inesperado. Informe o código de rastreio ao suporte.";
                break;
        }

        if (statusCode == HttpStatusCode.InternalServerError)
            _logger.LogError(exception, "Erro não tratado. TraceId: {TraceId}", context.TraceIdentifier);
        else
            _logger.LogWarning("Requisição falhou com {StatusCode}: {Message}", (int)statusCode, exception.Message);

        context.Response.Clear();
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var body = new
        {
            error = message,
            code,
            statusCode = (int)statusCode,
            traceId = context.TraceIdentifier,
            errors = details,
            // Em desenvolvimento ajuda a depurar; em produção fica oculto.
            exception = _environment.IsDevelopment() && statusCode == HttpStatusCode.InternalServerError
                ? exception.Message
                : null
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}

using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.Resources;

namespace TutorPupil.Api.Middleware;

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
            // Пробуем выполнить следующий middleware в цепочке
            await _next(context);
        }
        catch (Exception ex)
        {
            // Если произошла ошибка, логируем её (в консоль Docker)
            _logger.LogError(ex, "Произошла необработанная ошибка: {Message}", ex.Message);

            // Очищаем текущий ответ
            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            // Формируем безопасный ответ для клиента (без стек-трейса!)
            var language = UiLanguages.FromAcceptLanguage(context.Request.Headers.AcceptLanguage.ToString());
            var response = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = ApiText.Get("Произошла внутренняя ошибка сервера.", language),
                Detail = ApiText.Get("Пожалуйста, попробуйте позже.", language),
                Instance = context.Request.Path
            };

            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var jsonResponse = JsonSerializer.Serialize(response, options);

            await context.Response.WriteAsync(jsonResponse);
        }
    }
}
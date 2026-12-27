using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using TutorPupil.Application.Resources;

namespace TutorPupil.Api.Middleware;

/// <summary>Переводит пользовательские сообщения в ответах API по культуре запроса.</summary>
public sealed class LocalizationResultFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ObjectResult { Value: not null } result)
        {
            result.Value = Localize(result.Value);
        }

        await next();
    }

    private static object Localize(object value)
    {
        switch (value)
        {
            case string text:
                return ApiText.Get(text);

            case ValidationProblemDetails validation:
                TranslateProblem(validation);
                foreach (var key in validation.Errors.Keys.ToList())
                {
                    validation.Errors[key] = validation.Errors[key].Select(ApiText.Get).ToArray();
                }
                return validation;

            case ProblemDetails problem:
                TranslateProblem(problem);
                return problem;

            case SerializableError error:
                foreach (var key in error.Keys.ToList())
                {
                    error[key] = error[key] switch
                    {
                        string[] messages => messages.Select(ApiText.Get).ToArray(),
                        string message => ApiText.Get(message),
                        _ => error[key]
                    };
                }
                return error;

            default:
                return value;
        }
    }

    private static void TranslateProblem(ProblemDetails problem)
    {
        problem.Title = string.IsNullOrWhiteSpace(problem.Title) ? problem.Title : ApiText.Get(problem.Title);
        problem.Detail = string.IsNullOrWhiteSpace(problem.Detail) ? problem.Detail : ApiText.Get(problem.Detail);
        if (problem.Extensions.TryGetValue("errors", out var errors) && errors is IDictionary<string, string[]> map)
        {
            foreach (var key in map.Keys.ToList())
            {
                map[key] = map[key].Select(ApiText.Get).ToArray();
            }
        }
    }
}

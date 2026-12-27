using TutorPupil.Client.Contracts;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

/// <summary>Пара значение/подпись для выпадающих списков.</summary>
public sealed record OptionItem(string Value, string Display);

/// <summary>Подготовка сообщений об ошибках и подписей статусов.</summary>
public static class ResultFormatting
{
    public static string Format<T>(ServiceResult<T> result, string fallback)
    {
        var validationErrors = result.Errors?
            .SelectMany(e => e.Value)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
        return validationErrors is { Count: > 0 }
            ? string.Join(" ", validationErrors)
            : result.Detail ?? fallback;
    }

    public static string Format(ServiceResult result, string fallback)
    {
        var validationErrors = result.Errors?
            .SelectMany(e => e.Value)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
        return validationErrors is { Count: > 0 }
            ? string.Join(" ", validationErrors)
            : result.Detail ?? fallback;
    }

    public static string RequestStatus(string? status) => status switch
    {
        "Pending" => I18n.T("Ожидает ответа"),
        "Declined" => I18n.T("Отклонён"),
        "Accepted" => I18n.T("Принят"),
        _ => status ?? string.Empty
    };
}

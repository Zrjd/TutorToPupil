using Microsoft.AspNetCore.Components.Forms;
using TutorPupil.Client.Contracts;

namespace TutorPupil.Web.Client.Services;

/// <summary>Переносит ошибки API в <see cref="EditContext"/> формы.</summary>
internal static class FormErrors
{
    /// <summary>Применяет <see cref="ServiceResult.Errors"/> к полям модели.</summary>
    /// <returns>Сообщения без привязки к полю (ключ <c>form</c> или неизвестные поля).</returns>
    public static IReadOnlyList<string> Apply(EditContext editContext, ValidationMessageStore store, object model, ServiceResult result)
        => Apply(editContext, store, model, result.Errors, result.Detail);

    /// <summary>Применяет <see cref="ServiceResult{T}.Errors"/> к полям модели.</summary>
    public static IReadOnlyList<string> Apply<T>(EditContext editContext, ValidationMessageStore store, object model, ServiceResult<T> result)
        => Apply(editContext, store, model, result.Errors, result.Detail);

    private static IReadOnlyList<string> Apply(
        EditContext editContext,
        ValidationMessageStore store,
        object model,
        IReadOnlyDictionary<string, string[]>? errors,
        string? detail)
    {
        store.Clear();
        var summary = new List<string>();

        if (errors is { Count: > 0 })
        {
            foreach (var (key, messages) in errors)
            {
                if (messages is null || messages.Length == 0)
                    continue;

                if (TryMapField(model, key, out var field))
                {
                    foreach (var message in messages)
                        store.Add(field, message);
                }
                else
                {
                    summary.AddRange(messages);
                }
            }
        }

        if (summary.Count == 0 && !string.IsNullOrWhiteSpace(detail) && !HasAnyFieldErrors(editContext))
            summary.Add(detail);

        editContext.NotifyValidationStateChanged();
        return summary;
    }

    /// <summary>Есть ли ошибки, привязанные к полям.</summary>
    public static bool HasAnyFieldErrors(EditContext editContext)
        => editContext.GetValidationMessages().Any();

    /// <summary>Имя CSS-класса для невалидного поля.</summary>
    public static string InvalidClass(EditContext editContext, object model, string propertyName)
        => editContext.GetValidationMessages(new FieldIdentifier(model, propertyName)).Any() ? "is-invalid" : string.Empty;

    /// <summary>aria-invalid для невалидного поля.</summary>
    public static string AriaInvalid(EditContext editContext, object model, string propertyName)
        => editContext.GetValidationMessages(new FieldIdentifier(model, propertyName)).Any() ? "true" : "false";

    private static bool TryMapField(object model, string key, out FieldIdentifier field)
    {
        // "form" is a summary-only bucket.
        if (string.Equals(key, "form", StringComparison.OrdinalIgnoreCase))
        {
            field = default;
            return false;
        }

        var property = model.GetType().GetProperties()
            .FirstOrDefault(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase));

        if (property is null)
        {
            field = default;
            return false;
        }

        field = new FieldIdentifier(model, property.Name);
        return true;
    }
}

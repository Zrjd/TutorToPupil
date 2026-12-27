using System.Diagnostics;
using Microsoft.JSInterop;
using TutorPupil.Client.Localization;

namespace TutorPupil.Web.Client.Services;

/// <summary>Инициализация и переключение языка интерфейса в браузере.</summary>
public static class WebLocale
{
    /// <summary>
    /// Определяет стартовый язык: сохранённый локально, иначе язык браузера,
    /// иначе английский. Применяет его до первого рендера Blazor.
    /// </summary>
    public static async Task InitializeAsync(IJSRuntime js)
    {
        string? saved = null;
        try
        {
            saved = await js.InvokeAsync<string?>("tutorpupil.getSavedLanguage");
        }
        catch (JSException ex)
        {
            Debug.WriteLine($"Saved language read failed: {ex.Message}");
        }

        if (string.IsNullOrWhiteSpace(saved))
        {
            string? browser = null;
            try
            {
                browser = await js.InvokeAsync<string?>("tutorpupil.getBrowserLanguage");
            }
            catch (JSException ex)
            {
                Debug.WriteLine($"Browser language read failed: {ex.Message}");
            }

            saved = I18n.DetectFromLocale(browser);
        }

        await SetLanguageAsync(js, saved);
    }

    /// <summary>Сохраняет язык локально, переводит I18n и обновляет lang документа.</summary>
    public static async Task SetLanguageAsync(IJSRuntime js, string? language)
    {
        var normalized = I18n.Normalize(language);
        I18n.SetLanguage(normalized);
        try
        {
            await js.InvokeVoidAsync("tutorpupil.setLanguage", normalized);
        }
        catch (JSException ex)
        {
            Debug.WriteLine($"Document language update failed: {ex.Message}");
        }
    }
}

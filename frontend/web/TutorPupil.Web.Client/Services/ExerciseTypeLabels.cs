using TutorPupil.Client.Localization;
namespace TutorPupil.Web.Client.Services;

/// <summary>Русские названия типов упражнений для интерфейса.</summary>
internal static class ExerciseTypeLabels
{
    public static string Get(string? type) => type switch
    {
        "Vocabulary" => I18n.T("Словарное"),
        "GapFill" => I18n.T("С пропусками"),
        "SentenceBuild" => I18n.T("Сборка предложения"),
        _ => type ?? string.Empty
    };
}

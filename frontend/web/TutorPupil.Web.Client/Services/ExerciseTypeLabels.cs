namespace TutorPupil.Web.Client.Services;

/// <summary>Русские названия типов упражнений для интерфейса.</summary>
internal static class ExerciseTypeLabels
{
    public static string Get(string? type) => type switch
    {
        "Vocabulary" => "Словарное",
        "GapFill" => "С пропусками",
        "SentenceBuild" => "Сборка предложения",
        _ => type ?? string.Empty
    };
}

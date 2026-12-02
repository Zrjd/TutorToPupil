namespace TutorPupil.Application.Validators;

/// <summary>Shared rules for ISO 639 language codes.</summary>
public static class LanguageCodeRules
{
    /// <summary>Two to ten ASCII letters.</summary>
    public const string Pattern = "^[A-Za-z]{2,10}$";

    public const string Message = "Код языка должен состоять из 2–10 латинских букв, например en или ru.";
}

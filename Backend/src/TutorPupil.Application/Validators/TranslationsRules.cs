namespace TutorPupil.Application.Validators;

/// <summary>Общие правила для списка вариантов перевода.</summary>
public static class TranslationsRules
{
    public const int MaxVariants = 20;
    public const int MaxLength = 200;

    public static bool MaxCount(IReadOnlyCollection<string>? variants) =>
        variants is null || variants.Count <= MaxVariants;
}

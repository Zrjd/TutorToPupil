namespace TutorPupil.Application.DTO
{
    /// <summary>Упражнение вместе с содержимым своего типа.</summary>
    /// <param name="Exercise">Шапка упражнения.</param>
    /// <param name="VocabularyItems">Пары «слово — перевод» для типа Vocabulary; иначе null.</param>
    /// <param name="GapFillItems">Предложения с пропусками для типа GapFill; иначе null.</param>
    /// <param name="GapFillBlanks">Пропуски предложений для типа GapFill; иначе null.</param>
    /// <param name="SentenceBuildItems">Предложения для сборки для типа SentenceBuild; иначе null.</param>
    /// <param name="SentenceBuildWords">Слова и дистракторы для типа SentenceBuild; иначе null.</param>
    public record ExerciseDetailDto(
        ExerciseDto Exercise,
        IReadOnlyList<VocabularyItemDto>? VocabularyItems,
        IReadOnlyList<GapFillItemDto>? GapFillItems,
        IReadOnlyList<GapFillBlankDto>? GapFillBlanks,
        IReadOnlyList<SentenceBuildItemDto>? SentenceBuildItems,
        IReadOnlyList<SentenceBuildWordDto>? SentenceBuildWords
    );
}

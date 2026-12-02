namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Упражнение вместе с содержимым своего типа.</summary>
/// <param name="Exercise">Шапка упражнения.</param>
/// <param name="VocabularyItems">Пары «слово — перевод» для типа Vocabulary.</param>
/// <param name="GapFillItems">Предложения с пропусками для типа GapFill.</param>
/// <param name="GapFillBlanks">Пропуски предложений для типа GapFill.</param>
/// <param name="SentenceBuildItems">Предложения для сборки для типа SentenceBuild.</param>
/// <param name="SentenceBuildWords">Слова и дистракторы для типа SentenceBuild.</param>
public record ExerciseDetailDto(
    ExerciseDto Exercise,
    IReadOnlyList<VocabularyItemDto>? VocabularyItems,
    IReadOnlyList<GapFillItemDto>? GapFillItems,
    IReadOnlyList<GapFillBlankDto>? GapFillBlanks,
    IReadOnlyList<SentenceBuildItemDto>? SentenceBuildItems,
    IReadOnlyList<SentenceBuildWordDto>? SentenceBuildWords);
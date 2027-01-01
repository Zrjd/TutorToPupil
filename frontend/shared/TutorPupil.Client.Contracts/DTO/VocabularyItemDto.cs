using System.Text.Json.Serialization;

namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Пара «слово — перевод» в словарном упражнении.</summary>
/// <param name="Id">Идентификатор элемента.</param>
/// <param name="ExerciseId">Идентификатор упражнения.</param>
/// <param name="Order">Порядок в упражнении, начиная с 1.</param>
/// <param name="Word">Слово.</param>
/// <param name="Translations">Правильные варианты перевода слова.</param>
/// <param name="ImageMediaFileId">Идентификатор загруженной картинки.</param>
/// <param name="ExternalImageUrl">Внешний URL картинки.</param>
/// <param name="ImageUrl">URL для показа картинки: внешний адрес или публичный путь загруженного файла.</param>
public record VocabularyItemDto(
    int Id,
    int ExerciseId,
    int Order,
    string Word,
    IReadOnlyList<string> Translations,
    int? ImageMediaFileId,
    string? ExternalImageUrl,
    string? ImageUrl = null)
{
    /// <summary>Варианты перевода одной строкой для отображения.</summary>
    [JsonIgnore]
    public string TranslationsText => string.Join(", ", Translations);
}
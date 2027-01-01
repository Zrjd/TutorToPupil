namespace TutorPupil.Application.Requests;

/// <summary>Запрос на создание словарного упражнения.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Пары «слово — перевод»: вручную или ссылкой на словарную запись.</param>
/// <param name="SourceLanguage">Код языка оригинала по ISO 639-1; необязателен.</param>
/// <param name="TargetLanguage">Код языка перевода по ISO 639-1; необязателен.</param>
public record CreateVocabularyExerciseRequest(
    string Title,
    List<CreateVocabularyItemRequest> Items,
    string? SourceLanguage = null,
    string? TargetLanguage = null);

/// <summary>Пара «слово — перевод» в запросе на создание словаря.</summary>
/// <param name="Word">Слово; обязательно, если не задана словарная запись.</param>
/// <param name="Translations">Правильные варианты перевода; обязательны, если не задана словарная запись.</param>
/// <param name="ImageMediaFileId">Идентификатор загруженной картинки; взаимоисключающе с внешним URL.</param>
/// <param name="ExternalImageUrl">Внешний URL картинки; взаимоисключающе с загруженной картинкой.</param>
/// <param name="DictionaryEntryId">Идентификатор готовой словарной записи; взаимоисключающе с ручными полями.</param>
public record CreateVocabularyItemRequest(
    string? Word,
    IReadOnlyList<string>? Translations,
    int? ImageMediaFileId,
    string? ExternalImageUrl,
    int? DictionaryEntryId = null);

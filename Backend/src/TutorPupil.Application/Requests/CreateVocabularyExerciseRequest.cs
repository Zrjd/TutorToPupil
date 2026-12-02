namespace TutorPupil.Application.Requests;

/// <summary>Запрос на создание словарного упражнения.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Пары «слово — перевод».</param>
public record CreateVocabularyExerciseRequest(string Title, List<CreateVocabularyItemRequest> Items);

/// <summary>Пара «слово — перевод» в запросе на создание словаря.</summary>
/// <param name="Word">Слово.</param>
/// <param name="Translation">Перевод слова.</param>
/// <param name="ImageMediaFileId">Идентификатор загруженной картинки; взаимоисключающе с внешним URL.</param>
/// <param name="ExternalImageUrl">Внешний URL картинки; взаимоисключающе с загруженной картинкой.</param>
public record CreateVocabularyItemRequest(
    string Word,
    string Translation,
    int? ImageMediaFileId,
    string? ExternalImageUrl);

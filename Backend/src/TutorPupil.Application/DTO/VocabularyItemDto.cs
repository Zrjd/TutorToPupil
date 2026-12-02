namespace TutorPupil.Application.DTO
{
    /// <summary>Пара «слово — перевод» в словарном упражнении.</summary>
    /// <param name="Id">Идентификатор элемента.</param>
    /// <param name="ExerciseId">Идентификатор упражнения.</param>
    /// <param name="Order">Порядок в упражнении, начиная с 1.</param>
    /// <param name="Word">Слово.</param>
    /// <param name="Translation">Перевод слова.</param>
    /// <param name="ImageMediaFileId">Идентификатор загруженной картинки; задан не более чем один источник картинки.</param>
    /// <param name="ExternalImageUrl">Внешний URL картинки; задан не более чем один источник картинки.</param>
    public record VocabularyItemDto(
        int Id,
        int ExerciseId,
        int Order,
        string Word,
        string Translation,
        int? ImageMediaFileId,
        string? ExternalImageUrl
    );
}

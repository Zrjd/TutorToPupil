namespace TutorPupil.Application.Requests
{
    /// <summary>Создание словарной записи преподавателя.</summary>
    /// <param name="SourceLanguage">Код языка оригинала по ISO 639-1.</param>
    /// <param name="TargetLanguage">Код языка перевода по ISO 639-1.</param>
    /// <param name="Word">Слово.</param>
    /// <param name="Translation">Перевод слова.</param>
    /// <param name="ImageMediaFileId">Идентификатор загруженной картинки; взаимоисключающе с внешним URL.</param>
    /// <param name="ExternalImageUrl">Внешний URL картинки; взаимоисключающе с загруженной картинкой.</param>
    public record CreateDictionaryEntryRequest(
        string SourceLanguage,
        string TargetLanguage,
        string Word,
        string Translation,
        int? ImageMediaFileId,
        string? ExternalImageUrl);

    /// <summary>Изменение словарной записи преподавателя.</summary>
    /// <param name="SourceLanguage">Код языка оригинала по ISO 639-1.</param>
    /// <param name="TargetLanguage">Код языка перевода по ISO 639-1.</param>
    /// <param name="Word">Слово.</param>
    /// <param name="Translation">Перевод слова.</param>
    /// <param name="ImageMediaFileId">Идентификатор загруженной картинки; взаимоисключающе с внешним URL.</param>
    /// <param name="ExternalImageUrl">Внешний URL картинки; взаимоисключающе с загруженной картинкой.</param>
    public record UpdateDictionaryEntryRequest(
        string SourceLanguage,
        string TargetLanguage,
        string Word,
        string Translation,
        int? ImageMediaFileId,
        string? ExternalImageUrl);
}

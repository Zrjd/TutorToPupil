namespace TutorPupil.Application.DTO
{
    /// <summary>Словарная запись, доступная преподавателю.</summary>
    /// <param name="Id">Идентификатор записи.</param>
    /// <param name="TutorId">Идентификатор преподавателя-владельца; пусто для общей записи.</param>
    /// <param name="SourceLanguage">Код языка оригинала по ISO 639-1.</param>
    /// <param name="TargetLanguage">Код языка перевода по ISO 639-1.</param>
    /// <param name="Word">Слово.</param>
    /// <param name="Translations">Правильные варианты перевода слова в порядке отображения.</param>
    /// <param name="ImageMediaFileId">Идентификатор загруженной картинки; задан не более чем один источник картинки.</param>
    /// <param name="ExternalImageUrl">Внешний URL картинки; задан не более чем один источник картинки.</param>
    /// <param name="CreatedAt">Время создания в UTC.</param>
    /// <param name="UpdatedAt">Время последнего изменения в UTC.</param>
    /// <param name="IsArchived">Признак архивной записи.</param>
    /// <param name="IsShared">Признак общей записи, доступной всем преподавателям только для чтения.</param>
    public record DictionaryEntryDto(
        int Id,
        int? TutorId,
        string SourceLanguage,
        string TargetLanguage,
        string Word,
        IReadOnlyList<string> Translations,
        int? ImageMediaFileId,
        string? ExternalImageUrl,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        bool IsArchived,
        bool IsShared
    );
}

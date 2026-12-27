namespace TutorPupil.Application.DTO
{
    /// <summary>Шапка упражнения для клиента; содержимое хранится в таблицах конкретного типа.</summary>
    /// <param name="Id">Идентификатор упражнения.</param>
    /// <param name="TutorId">Идентификатор преподавателя-владельца.</param>
    /// <param name="Type">Тип упражнения по контракту клиента: Vocabulary, GapFill, SentenceBuild. Неизвестный тип означает, что клиенту нужно обновиться.</param>
    /// <param name="SchemaVersion">Версия схемы данных для выбранного типа упражнения.</param>
    /// <param name="Title">Название упражнения.</param>
    /// <param name="CreatedAt">Время создания в UTC.</param>
    /// <param name="UpdatedAt">Время последнего изменения в UTC.</param>
    /// <param name="IsArchived">Признак архивного упражнения.</param>
    /// <param name="SourceLanguage">Код языка оригинала; пусто, если направление не задано.</param>
    /// <param name="TargetLanguage">Код языка перевода; пусто, если направление не задано.</param>
    /// <param name="IsPublic">Признак общедоступного упражнения.</param>
    public record ExerciseDto(
        int Id,
        int TutorId,
        string Type,
        int SchemaVersion,
        string Title,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        bool IsArchived,
        string? SourceLanguage = null,
        string? TargetLanguage = null,
        bool IsPublic = false
    );
}

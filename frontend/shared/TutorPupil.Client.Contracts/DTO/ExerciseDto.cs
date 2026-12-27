namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Шапка упражнения для клиента.</summary>
/// <param name="Id">Идентификатор упражнения.</param>
/// <param name="TutorId">Идентификатор преподавателя-владельца.</param>
/// <param name="Type">Тип упражнения: Vocabulary, GapFill, SentenceBuild.</param>
/// <param name="SchemaVersion">Версия схемы данных.</param>
/// <param name="Title">Название упражнения.</param>
/// <param name="CreatedAt">Время создания в UTC.</param>
/// <param name="UpdatedAt">Время последнего изменения в UTC.</param>
/// <param name="IsArchived">Признак архивного упражнения.</param>
/// <param name="SourceLanguage">Код языка оригинала.</param>
/// <param name="TargetLanguage">Код языка перевода.</param>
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
    bool IsPublic = false);
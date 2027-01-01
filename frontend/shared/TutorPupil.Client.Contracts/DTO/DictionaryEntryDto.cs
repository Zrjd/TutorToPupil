using System.Text.Json.Serialization;

namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Словарная запись, доступная преподавателю.</summary>
/// <param name="Id">Идентификатор записи.</param>
/// <param name="TutorId">Идентификатор преподавателя-владельца; null для общей записи.</param>
/// <param name="SourceLanguage">Код языка оригинала по ISO 639-1.</param>
/// <param name="TargetLanguage">Код языка перевода по ISO 639-1.</param>
/// <param name="Word">Слово.</param>
/// <param name="Translations">Правильные варианты перевода слова.</param>
/// <param name="ImageMediaFileId">Идентификатор загруженной картинки.</param>
/// <param name="ExternalImageUrl">Внешний URL картинки.</param>
/// <param name="CreatedAt">Время создания в UTC.</param>
/// <param name="UpdatedAt">Время последнего изменения в UTC.</param>
/// <param name="IsArchived">Признак архивной записи.</param>
/// <param name="IsShared">Признак общей записи.</param>
public record DictionaryEntryDto
{
    /// <summary>Идентификатор записи.</summary>
    public int Id { get; set; }

    /// <summary>Идентификатор преподавателя-владельца; null для общей записи.</summary>
    public int? TutorId { get; set; }

    /// <summary>Код языка оригинала по ISO 639-1.</summary>
    public string SourceLanguage { get; set; } = string.Empty;

    /// <summary>Код языка перевода по ISO 639-1.</summary>
    public string TargetLanguage { get; set; } = string.Empty;

    /// <summary>Слово.</summary>
    public string Word { get; set; } = string.Empty;

    /// <summary>Правильные варианты перевода слова.</summary>
    public List<string> Translations { get; set; } = new();

    /// <summary>Идентификатор загруженной картинки.</summary>
    public int? ImageMediaFileId { get; set; }

    /// <summary>Внешний URL картинки.</summary>
    public string? ExternalImageUrl { get; set; }

    /// <summary>Время создания в UTC.</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>Время последнего изменения в UTC.</summary>
    public DateTime UpdatedAt { get; set; }

    /// <summary>Признак архивной записи.</summary>
    public bool IsArchived { get; set; }

    /// <summary>Признак общей записи.</summary>
    public bool IsShared { get; set; }

    /// <summary>Варианты перевода одной строкой для отображения.</summary>
    [JsonIgnore]
    public string TranslationsText => string.Join(", ", Translations);
}
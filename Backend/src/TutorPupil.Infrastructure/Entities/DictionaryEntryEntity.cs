namespace TutorPupil.Infrastructure.Entities;

/// <summary>
/// Reusable dictionary entry. A null <see cref="TutorId"/> marks a shared entry that
/// every tutor may read but only an administrator may change.
/// </summary>
public class DictionaryEntryEntity
{
    public int Id { get; set; }

    /// <summary>Owning tutor; null for a shared entry.</summary>
    public int? TutorId { get; set; }

    /// <summary>ISO 639-1 source language code, lowercase.</summary>
    public string SourceLanguage { get; set; } = string.Empty;

    /// <summary>ISO 639-1 target language code, lowercase.</summary>
    public string TargetLanguage { get; set; } = string.Empty;

    public string Word { get; set; } = string.Empty;

    /// <summary>Правильные варианты перевода в порядке отображения.</summary>
    public List<DictionaryEntryTranslationEntity> Translations { get; set; } = new();

    /// <summary>Stored image. At most one of the two image sources may be set.</summary>
    public int? ImageMediaFileId { get; set; }

    /// <summary>External image URL. At most one of the two image sources may be set.</summary>
    public string? ExternalImageUrl { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsArchived { get; set; }

    public TutorEntity? Tutor { get; set; }
    public MediaFileEntity? ImageMediaFile { get; set; }
}

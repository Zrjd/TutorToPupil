// src/TutorPupil.Infrastructure/Entities/ExerciseEntity.cs
namespace TutorPupil.Infrastructure.Entities;

/// <summary>
/// Shared header for every exercise kind. Content lives in the per-kind tables.
/// </summary>
public class ExerciseEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }

    /// <summary>Client contract value: Vocabulary, GapFill, SentenceBuild today.</summary>
    public string Type { get; set; } = string.Empty;
    public int SchemaVersion { get; set; } = 1;
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsArchived { get; set; }

    /// <summary>Общедоступное упражнение: его можно смотреть в каталоге и выдавать чужим ученикам.</summary>
    public bool IsPublic { get; set; }

    /// <summary>ISO 639-1 source language code; null for exercises without a direction.</summary>
    public string? SourceLanguage { get; set; }

    /// <summary>ISO 639-1 target language code; null for exercises without a direction.</summary>
    public string? TargetLanguage { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
    public ICollection<VocabularyItemEntity> VocabularyItems { get; set; } = new List<VocabularyItemEntity>();
    public ICollection<GapFillItemEntity> GapFillItems { get; set; } = new List<GapFillItemEntity>();
    public ICollection<SentenceBuildItemEntity> SentenceBuildItems { get; set; } = new List<SentenceBuildItemEntity>();
}

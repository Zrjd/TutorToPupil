// src/TutorPupil.Infrastructure/Entities/VocabularyItemEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class VocabularyItemEntity
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int Order { get; set; }
    public string Word { get; set; } = string.Empty;

    /// <summary>Правильные варианты перевода в порядке отображения.</summary>
    public List<VocabularyItemTranslationEntity> Translations { get; set; } = new();

    /// <summary>Stored image. Exactly one of the two image sources may be set.</summary>
    public int? ImageMediaFileId { get; set; }

    /// <summary>External image URL. Exactly one of the two image sources may be set.</summary>
    public string? ExternalImageUrl { get; set; }

    public ExerciseEntity Exercise { get; set; } = null!;
    public MediaFileEntity? ImageMediaFile { get; set; }
}

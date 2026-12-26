// src/TutorPupil.Infrastructure/Entities/SentenceBuildItemEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class SentenceBuildItemEntity
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int Order { get; set; }

    /// <summary>Original sentence split into words for assembly.</summary>
    public string Original { get; set; } = string.Empty;

    /// <summary>Translation shown as the hint.</summary>
    public string Translation { get; set; } = string.Empty;

    public ExerciseEntity Exercise { get; set; } = null!;
    public ICollection<SentenceBuildWordEntity> Words { get; set; } = new List<SentenceBuildWordEntity>();
}

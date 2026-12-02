// src/TutorPupil.Infrastructure/Entities/SentenceBuildItemEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class SentenceBuildItemEntity
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int Order { get; set; }

    /// <summary>Translation shown as the hint.</summary>
    public string Translation { get; set; } = string.Empty;

    public ExerciseEntity Exercise { get; set; } = null!;
    public ICollection<SentenceBuildWordEntity> Words { get; set; } = new List<SentenceBuildWordEntity>();
}

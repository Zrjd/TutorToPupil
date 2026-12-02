// src/TutorPupil.Infrastructure/Entities/GapFillItemEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class GapFillItemEntity
{
    public int Id { get; set; }
    public int ExerciseId { get; set; }
    public int Order { get; set; }

    /// <summary>Sentence with ___ marking each blank.</summary>
    public string Text { get; set; } = string.Empty;

    public ExerciseEntity Exercise { get; set; } = null!;
    public ICollection<GapFillBlankEntity> Blanks { get; set; } = new List<GapFillBlankEntity>();
}

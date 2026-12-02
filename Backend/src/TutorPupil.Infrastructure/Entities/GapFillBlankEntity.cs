// src/TutorPupil.Infrastructure/Entities/GapFillBlankEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class GapFillBlankEntity
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public int Position { get; set; }

    /// <summary>JSON array of accepted answers, order does not matter.</summary>
    public string AcceptedAnswers { get; set; } = "[]";

    public GapFillItemEntity Item { get; set; } = null!;
}

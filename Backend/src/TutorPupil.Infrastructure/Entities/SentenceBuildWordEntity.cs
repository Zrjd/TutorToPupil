// src/TutorPupil.Infrastructure/Entities/SentenceBuildWordEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class SentenceBuildWordEntity
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public string Word { get; set; } = string.Empty;

    /// <summary>Display order inside the word bank.</summary>
    public int BankOrder { get; set; }

    /// <summary>Correct position in the sentence. Null for a distractor.</summary>
    public int? AnswerPosition { get; set; }

    public SentenceBuildItemEntity Item { get; set; } = null!;
}

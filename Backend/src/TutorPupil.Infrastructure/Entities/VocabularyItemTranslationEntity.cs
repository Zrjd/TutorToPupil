namespace TutorPupil.Infrastructure.Entities;

/// <summary>Один правильный вариант перевода слова в упражнении.</summary>
public class VocabularyItemTranslationEntity
{
    public int Id { get; set; }
    public int VocabularyItemId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Ordinal { get; set; }

    public VocabularyItemEntity VocabularyItem { get; set; } = null!;
}

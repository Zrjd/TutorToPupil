namespace TutorPupil.Infrastructure.Entities;

/// <summary>Один правильный вариант перевода словарной записи.</summary>
public class DictionaryEntryTranslationEntity
{
    public int Id { get; set; }
    public int DictionaryEntryId { get; set; }
    public string Text { get; set; } = string.Empty;
    public int Ordinal { get; set; }

    public DictionaryEntryEntity DictionaryEntry { get; set; } = null!;
}

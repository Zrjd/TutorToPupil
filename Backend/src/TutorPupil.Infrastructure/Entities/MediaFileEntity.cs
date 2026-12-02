// src/TutorPupil.Infrastructure/Entities/MediaFileEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class MediaFileEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
}

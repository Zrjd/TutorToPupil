// src/TutorPupil.Infrastructure/Entities/TutorEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class TutorEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty; // Математика, Физика и т.д.
    public decimal HourlyRate { get; set; }

    /// <summary>Краткое описание для учеников.</summary>
    public string Bio { get; set; } = string.Empty;

    /// <summary>Показывать репетитора новым ученикам.</summary>
    public bool IsAvailable { get; set; }

    /// <summary>Linked identity account. Null until the tutor is linked.</summary>
    public int? UserId { get; set; }

    public UserEntity? User { get; set; }

    public ICollection<TutorLevelEntity> Levels { get; set; } = new List<TutorLevelEntity>();
}

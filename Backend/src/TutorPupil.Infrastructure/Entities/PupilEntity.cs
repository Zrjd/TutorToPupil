// src/TutorPupil.Infrastructure/Entities/PupilEntity.cs
namespace TutorPupil.Infrastructure.Entities;

public class PupilEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Grade { get; set; } // Класс обучения
    public string ContactInfo { get; set; } = string.Empty; // Телефон/email

    /// <summary>Linked identity account. Null until the pupil is linked.</summary>
    public int? UserId { get; set; }

    public UserEntity? User { get; set; }
}

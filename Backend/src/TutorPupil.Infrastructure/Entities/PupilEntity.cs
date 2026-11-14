// src/TutorPupil.Infrastructure/Entities/TutorEntity.cs
// src/TutorPupil.Infrastructure/Entities/PupilEntity.cs
public class PupilEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Grade { get; set; } // Класс обучения
    public string ContactInfo { get; set; } = string.Empty; // Телефон/email
}

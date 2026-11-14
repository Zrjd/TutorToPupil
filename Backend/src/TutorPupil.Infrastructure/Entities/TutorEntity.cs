// src/TutorPupil.Infrastructure/Entities/TutorEntity.cs
public class TutorEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty; // Математика, Физика и т.д.
    public decimal HourlyRate { get; set; }
}

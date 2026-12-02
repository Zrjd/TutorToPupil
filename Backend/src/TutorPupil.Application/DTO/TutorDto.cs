// src/TutorPupil.Application/DTO/TutorDto.cs
namespace TutorPupil.Application.DTO
{
    /// <summary>Преподаватель.</summary>
    /// <param name="Id">Идентификатор преподавателя.</param>
    /// <param name="Name">Имя преподавателя.</param>
    /// <param name="Subject">Предмет.</param>
    /// <param name="HourlyRate">Стоимость часа занятий.</param>
    public record TutorDto(int Id, string Name, string Subject, decimal HourlyRate);
}

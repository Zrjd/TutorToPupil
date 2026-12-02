// src/TutorPupil.Application/DTO/PupilDto.cs
namespace TutorPupil.Application.DTO
{
    /// <summary>Ученик.</summary>
    /// <param name="Id">Идентификатор ученика.</param>
    /// <param name="Name">Имя ученика.</param>
    /// <param name="Grade">Класс обучения.</param>
    /// <param name="ContactInfo">Телефон или электронная почта.</param>
    public record PupilDto(int Id, string Name, int Grade, string ContactInfo);
}

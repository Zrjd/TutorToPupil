// src/TutorPupil.Application/DTOs/TutorDto.cs
namespace TutorPupil.Application.DTO
{
    public record TutorDto(int Id, string Name, string Subject, decimal HourlyRate);
}
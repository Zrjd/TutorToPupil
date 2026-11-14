// src/TutorPupil.Application/Services/ITutorService.cs
using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface ITutorService
    {
        Task<List<TutorDto>> GetAllAsync();
        Task<TutorDto?> GetByIdAsync(int id);
        Task<TutorDto> CreateAsync(string name, string subject, decimal hourlyRate);
    }
}
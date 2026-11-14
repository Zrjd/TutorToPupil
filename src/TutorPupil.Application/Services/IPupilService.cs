// src/TutorPupil.Application/Services/ITutorService.cs
using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    // src/TutorPupil.Application/Services/IPupilService.cs
    public interface IPupilService
    {
        Task<List<PupilDto>> GetAllAsync();
        Task<PupilDto?> GetByIdAsync(int id);
        Task<PupilDto> CreateAsync(string name, int grade, string contactInfo);
    }
}
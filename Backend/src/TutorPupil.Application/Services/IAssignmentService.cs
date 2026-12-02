using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IAssignmentService
    {
        Task<List<AssignmentDto>> GetAllAsync();
        Task<AssignmentDto?> GetByIdAsync(int id);
        Task<AssignmentDto> CreateAsync(int exerciseId, int tutorId, int? groupId, int? pupilId, DateTime assignedAt, DateTime? dueAt, bool isLocked);
    }
}
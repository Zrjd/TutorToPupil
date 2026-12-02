using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface ISubmissionService
    {
        Task<List<SubmissionDto>> GetAllAsync();
        Task<SubmissionDto?> GetByIdAsync(int id);
        Task<SubmissionDto> CreateAsync(int assignmentId, int pupilId, int attemptNumber, int score, int maxScore, string status, DateTime startedAt, DateTime? submittedAt);
    }
}
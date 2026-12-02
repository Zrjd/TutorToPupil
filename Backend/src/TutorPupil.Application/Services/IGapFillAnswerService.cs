using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IGapFillAnswerService
    {
        Task<List<GapFillAnswerDto>> GetAllAsync();
        Task<GapFillAnswerDto?> GetByIdAsync(int id);
        Task<GapFillAnswerDto> CreateAsync(int submissionId, int blankId, string givenText, bool isCorrect);
    }
}
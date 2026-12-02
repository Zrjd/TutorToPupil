using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface ISentenceBuildAnswerService
    {
        Task<List<SentenceBuildAnswerDto>> GetAllAsync();
        Task<SentenceBuildAnswerDto?> GetByIdAsync(int id);
        Task<SentenceBuildAnswerDto> CreateAsync(int submissionId, int itemId, string selectedWordIds, bool isCorrect);
    }
}
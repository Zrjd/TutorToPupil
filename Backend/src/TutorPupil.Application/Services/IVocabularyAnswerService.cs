using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IVocabularyAnswerService
    {
        Task<List<VocabularyAnswerDto>> GetAllAsync();
        Task<VocabularyAnswerDto?> GetByIdAsync(int id);
        Task<VocabularyAnswerDto> CreateAsync(int submissionId, int itemId, string givenText, bool isCorrect);
    }
}
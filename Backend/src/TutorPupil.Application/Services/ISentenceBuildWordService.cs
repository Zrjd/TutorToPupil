using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface ISentenceBuildWordService
    {
        Task<List<SentenceBuildWordDto>> GetAllAsync();
        Task<SentenceBuildWordDto?> GetByIdAsync(int id);
        Task<SentenceBuildWordDto> CreateAsync(int itemId, string word, int bankOrder, int? answerPosition);
    }
}
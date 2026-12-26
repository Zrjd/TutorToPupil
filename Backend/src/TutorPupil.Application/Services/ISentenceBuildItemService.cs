using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface ISentenceBuildItemService
    {
        Task<List<SentenceBuildItemDto>> GetAllAsync();
        Task<SentenceBuildItemDto?> GetByIdAsync(int id);
        Task<SentenceBuildItemDto> CreateAsync(int exerciseId, int order, string original, string translation);
    }
}
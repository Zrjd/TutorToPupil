using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IVocabularyItemService
    {
        Task<List<VocabularyItemDto>> GetAllAsync();
        Task<VocabularyItemDto?> GetByIdAsync(int id);
        Task<VocabularyItemDto> CreateAsync(int exerciseId, int order, string word, IReadOnlyList<string> translations, int? imageMediaFileId, string? externalImageUrl);
    }
}

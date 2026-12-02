using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IGapFillItemService
    {
        Task<List<GapFillItemDto>> GetAllAsync();
        Task<GapFillItemDto?> GetByIdAsync(int id);
        Task<GapFillItemDto> CreateAsync(int exerciseId, int order, string text);
    }
}
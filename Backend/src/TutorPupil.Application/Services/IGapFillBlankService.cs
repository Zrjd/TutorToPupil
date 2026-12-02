using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IGapFillBlankService
    {
        Task<List<GapFillBlankDto>> GetAllAsync();
        Task<GapFillBlankDto?> GetByIdAsync(int id);
        Task<GapFillBlankDto> CreateAsync(int itemId, int position, string acceptedAnswers);
    }
}
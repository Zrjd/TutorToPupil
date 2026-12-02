using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services
{
    public interface IMediaFileService
    {
        Task<List<MediaFileDto>> GetAllAsync();
        Task<MediaFileDto?> GetByIdAsync(int id);
        Task<MediaFileDto> CreateAsync(int tutorId, string storageKey, string contentType, long sizeBytes, string originalFileName, DateTime createdAt);
    }
}
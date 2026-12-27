using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IMediaFileService
    {
        Task<List<MediaFileDto>> GetAllAsync();
        Task<MediaFileDto?> GetByIdAsync(int id);
        Task<MediaFileDto> CreateAsync(int tutorId, string storageKey, string contentType, long sizeBytes, string originalFileName, DateTime createdAt);

        /// <summary>Загружает картинку JPEG, PNG или WebP до 100 КБ от имени преподавателя.</summary>
        Task<ServiceResult<MediaFileDto>> UploadImageAsync(
            int userId,
            UploadMediaFileRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>Открывает загруженную картинку по публичному ключу.</summary>
        Task<ServiceResult<MediaFileContentDto>> GetImageAsync(
            string storageKey,
            CancellationToken cancellationToken = default);
    }
}
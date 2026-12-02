using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class MediaFileRepository : IMediaFileService
    {
        private readonly AppDbContext _db;

        public MediaFileRepository(AppDbContext db) => _db = db;

        public MediaFileRepository()
        {
        }

        public async Task<List<MediaFileDto>> GetAllAsync()
        {
            return await _db.MediaFiles
                .AsNoTracking()
                .Select(m => new MediaFileDto(
                    m.Id, m.TutorId, m.StorageKey, m.ContentType, m.SizeBytes, m.OriginalFileName, m.CreatedAt))
                .ToListAsync();
        }

        public async Task<MediaFileDto?> GetByIdAsync(int id)
        {
            var m = await _db.MediaFiles.FindAsync(id);
            return m is null ? null : new MediaFileDto(
                m.Id, m.TutorId, m.StorageKey, m.ContentType, m.SizeBytes, m.OriginalFileName, m.CreatedAt);
        }

        public async Task<MediaFileDto> CreateAsync(int tutorId, string storageKey, string contentType, long sizeBytes, string originalFileName, DateTime createdAt)
        {
            var entity = new MediaFileEntity
            {
                TutorId = tutorId,
                StorageKey = storageKey,
                ContentType = contentType,
                SizeBytes = sizeBytes,
                OriginalFileName = originalFileName,
                CreatedAt = createdAt
            };
            _db.MediaFiles.Add(entity);
            await _db.SaveChangesAsync();
            return new MediaFileDto(
                entity.Id, entity.TutorId, entity.StorageKey, entity.ContentType, entity.SizeBytes, entity.OriginalFileName, entity.CreatedAt);
        }
    }
}
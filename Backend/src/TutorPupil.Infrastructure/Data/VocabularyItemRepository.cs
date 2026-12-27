using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class VocabularyItemRepository : IVocabularyItemService
    {
        private readonly AppDbContext _db;

        public VocabularyItemRepository(AppDbContext db) => _db = db;

        public async Task<List<VocabularyItemDto>> GetAllAsync()
        {
            return await Project(_db.VocabularyItems.AsNoTracking()).ToListAsync();
        }

        public async Task<VocabularyItemDto?> GetByIdAsync(int id)
        {
            return await Project(_db.VocabularyItems
                    .AsNoTracking()
                    .Where(v => v.Id == id))
                .FirstOrDefaultAsync();
        }

        public async Task<VocabularyItemDto> CreateAsync(int exerciseId, int order, string word, string translation, int? imageMediaFileId, string? externalImageUrl)
        {
            var entity = new VocabularyItemEntity
            {
                ExerciseId = exerciseId,
                Order = order,
                Word = word,
                Translation = translation,
                ImageMediaFileId = imageMediaFileId,
                ExternalImageUrl = externalImageUrl
            };
            _db.VocabularyItems.Add(entity);
            await _db.SaveChangesAsync();

            return await Project(_db.VocabularyItems
                    .AsNoTracking()
                    .Where(v => v.Id == entity.Id))
                .SingleAsync();
        }

        private static IQueryable<VocabularyItemDto> Project(IQueryable<VocabularyItemEntity> query) =>
            query.Select(v => new VocabularyItemDto(
                v.Id,
                v.ExerciseId,
                v.Order,
                v.Word,
                v.Translation,
                v.ImageMediaFileId,
                v.ExternalImageUrl,
                v.ExternalImageUrl != null
                    ? v.ExternalImageUrl
                    : (v.ImageMediaFile != null && v.ImageMediaFile.StorageKey != null
                        ? MediaFilePaths.PublicFile(v.ImageMediaFile.StorageKey)
                        : null)));
    }
}

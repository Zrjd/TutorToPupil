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

        public VocabularyItemRepository()
        {
        }

        public async Task<List<VocabularyItemDto>> GetAllAsync()
        {
            return await _db.VocabularyItems
                .AsNoTracking()
                .Select(v => new VocabularyItemDto(
                    v.Id, v.ExerciseId, v.Order, v.Word, v.Translation, v.ImageMediaFileId, v.ExternalImageUrl))
                .ToListAsync();
        }

        public async Task<VocabularyItemDto?> GetByIdAsync(int id)
        {
            var v = await _db.VocabularyItems.FindAsync(id);
            return v is null ? null : new VocabularyItemDto(
                v.Id, v.ExerciseId, v.Order, v.Word, v.Translation, v.ImageMediaFileId, v.ExternalImageUrl);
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
            return new VocabularyItemDto(
                entity.Id, entity.ExerciseId, entity.Order, entity.Word, entity.Translation, entity.ImageMediaFileId, entity.ExternalImageUrl);
        }
    }
}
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

        public async Task<VocabularyItemDto> CreateAsync(int exerciseId, int order, string word, IReadOnlyList<string> translations, int? imageMediaFileId, string? externalImageUrl)
        {
            var entity = new VocabularyItemEntity
            {
                ExerciseId = exerciseId,
                Order = order,
                Word = word,
                ImageMediaFileId = imageMediaFileId,
                ExternalImageUrl = externalImageUrl
            };

            var ordinal = 0;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var translation in translations)
            {
                var trimmed = translation?.Trim();
                if (string.IsNullOrWhiteSpace(trimmed) || !seen.Add(trimmed))
                {
                    continue;
                }

                entity.Translations.Add(new VocabularyItemTranslationEntity
                {
                    Text = trimmed,
                    Ordinal = ++ordinal
                });
            }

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
                v.Translations.OrderBy(t => t.Ordinal).Select(t => t.Text).ToList(),
                v.ImageMediaFileId,
                v.ExternalImageUrl,
                v.ExternalImageUrl != null
                    ? v.ExternalImageUrl
                    : (v.ImageMediaFile != null && v.ImageMediaFile.StorageKey != null
                        ? MediaFilePaths.PublicFile(v.ImageMediaFile.StorageKey)
                        : null)));
    }
}

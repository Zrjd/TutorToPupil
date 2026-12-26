using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class SentenceBuildItemRepository : ISentenceBuildItemService
    {
        private readonly AppDbContext _db;

        public SentenceBuildItemRepository(AppDbContext db) => _db = db;



        public async Task<List<SentenceBuildItemDto>> GetAllAsync()
        {
            return await _db.SentenceBuildItems
                .AsNoTracking()
                .Select(i => new SentenceBuildItemDto(
                    i.Id, i.ExerciseId, i.Order, i.Original, i.Translation))
                .ToListAsync();
        }

        public async Task<SentenceBuildItemDto?> GetByIdAsync(int id)
        {
            var i = await _db.SentenceBuildItems.FindAsync(id);
            return i is null ? null : new SentenceBuildItemDto(
                i.Id, i.ExerciseId, i.Order, i.Original, i.Translation);
        }

        public async Task<SentenceBuildItemDto> CreateAsync(int exerciseId, int order, string original, string translation)
        {
            var entity = new SentenceBuildItemEntity
            {
                ExerciseId = exerciseId,
                Order = order,
                Original = original,
                Translation = translation
            };
            _db.SentenceBuildItems.Add(entity);
            await _db.SaveChangesAsync();
            return new SentenceBuildItemDto(
                entity.Id, entity.ExerciseId, entity.Order, entity.Original, entity.Translation);
        }
    }
}
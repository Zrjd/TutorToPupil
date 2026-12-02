using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class GapFillItemRepository : IGapFillItemService
    {
        private readonly AppDbContext _db;

        public GapFillItemRepository(AppDbContext db) => _db = db;

        public GapFillItemRepository()
        {
        }

        public async Task<List<GapFillItemDto>> GetAllAsync()
        {
            return await _db.GapFillItems
                .AsNoTracking()
                .Select(i => new GapFillItemDto(
                    i.Id, i.ExerciseId, i.Order, i.Text))
                .ToListAsync();
        }

        public async Task<GapFillItemDto?> GetByIdAsync(int id)
        {
            var i = await _db.GapFillItems.FindAsync(id);
            return i is null ? null : new GapFillItemDto(
                i.Id, i.ExerciseId, i.Order, i.Text);
        }

        public async Task<GapFillItemDto> CreateAsync(int exerciseId, int order, string text)
        {
            var entity = new GapFillItemEntity
            {
                ExerciseId = exerciseId,
                Order = order,
                Text = text
            };
            _db.GapFillItems.Add(entity);
            await _db.SaveChangesAsync();
            return new GapFillItemDto(
                entity.Id, entity.ExerciseId, entity.Order, entity.Text);
        }
    }
}
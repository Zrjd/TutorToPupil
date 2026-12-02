using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class GapFillBlankRepository : IGapFillBlankService
    {
        private readonly AppDbContext _db;

        public GapFillBlankRepository(AppDbContext db) => _db = db;

        public GapFillBlankRepository()
        {
        }

        public async Task<List<GapFillBlankDto>> GetAllAsync()
        {
            return await _db.GapFillBlanks
                .AsNoTracking()
                .Select(b => new GapFillBlankDto(
                    b.Id, b.ItemId, b.Position, b.AcceptedAnswers))
                .ToListAsync();
        }

        public async Task<GapFillBlankDto?> GetByIdAsync(int id)
        {
            var b = await _db.GapFillBlanks.FindAsync(id);
            return b is null ? null : new GapFillBlankDto(
                b.Id, b.ItemId, b.Position, b.AcceptedAnswers);
        }

        public async Task<GapFillBlankDto> CreateAsync(int itemId, int position, string acceptedAnswers)
        {
            var entity = new GapFillBlankEntity
            {
                ItemId = itemId,
                Position = position,
                AcceptedAnswers = acceptedAnswers
            };
            _db.GapFillBlanks.Add(entity);
            await _db.SaveChangesAsync();
            return new GapFillBlankDto(
                entity.Id, entity.ItemId, entity.Position, entity.AcceptedAnswers);
        }
    }
}
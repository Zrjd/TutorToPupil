using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class SentenceBuildWordRepository : ISentenceBuildWordService
    {
        private readonly AppDbContext _db;

        public SentenceBuildWordRepository(AppDbContext db) => _db = db;

        public SentenceBuildWordRepository()
        {
        }

        public async Task<List<SentenceBuildWordDto>> GetAllAsync()
        {
            return await _db.SentenceBuildWords
                .AsNoTracking()
                .Select(w => new SentenceBuildWordDto(
                    w.Id, w.ItemId, w.Word, w.BankOrder, w.AnswerPosition))
                .ToListAsync();
        }

        public async Task<SentenceBuildWordDto?> GetByIdAsync(int id)
        {
            var w = await _db.SentenceBuildWords.FindAsync(id);
            return w is null ? null : new SentenceBuildWordDto(
                w.Id, w.ItemId, w.Word, w.BankOrder, w.AnswerPosition);
        }

        public async Task<SentenceBuildWordDto> CreateAsync(int itemId, string word, int bankOrder, int? answerPosition)
        {
            var entity = new SentenceBuildWordEntity
            {
                ItemId = itemId,
                Word = word,
                BankOrder = bankOrder,
                AnswerPosition = answerPosition
            };
            _db.SentenceBuildWords.Add(entity);
            await _db.SaveChangesAsync();
            return new SentenceBuildWordDto(
                entity.Id, entity.ItemId, entity.Word, entity.BankOrder, entity.AnswerPosition);
        }
    }
}
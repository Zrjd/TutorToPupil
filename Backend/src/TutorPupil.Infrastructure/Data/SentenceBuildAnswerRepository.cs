using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class SentenceBuildAnswerRepository : ISentenceBuildAnswerService
    {
        private readonly AppDbContext _db;

        public SentenceBuildAnswerRepository(AppDbContext db) => _db = db;

        public SentenceBuildAnswerRepository()
        {
        }

        public async Task<List<SentenceBuildAnswerDto>> GetAllAsync()
        {
            return await _db.SentenceBuildAnswers
                .AsNoTracking()
                .Select(a => new SentenceBuildAnswerDto(
                    a.Id, a.SubmissionId, a.ItemId, a.SelectedWordIds, a.IsCorrect))
                .ToListAsync();
        }

        public async Task<SentenceBuildAnswerDto?> GetByIdAsync(int id)
        {
            var a = await _db.SentenceBuildAnswers.FindAsync(id);
            return a is null ? null : new SentenceBuildAnswerDto(
                a.Id, a.SubmissionId, a.ItemId, a.SelectedWordIds, a.IsCorrect);
        }

        public async Task<SentenceBuildAnswerDto> CreateAsync(int submissionId, int itemId, string selectedWordIds, bool isCorrect)
        {
            var entity = new SentenceBuildAnswerEntity
            {
                SubmissionId = submissionId,
                ItemId = itemId,
                SelectedWordIds = selectedWordIds,
                IsCorrect = isCorrect
            };
            _db.SentenceBuildAnswers.Add(entity);
            await _db.SaveChangesAsync();
            return new SentenceBuildAnswerDto(
                entity.Id, entity.SubmissionId, entity.ItemId, entity.SelectedWordIds, entity.IsCorrect);
        }
    }
}
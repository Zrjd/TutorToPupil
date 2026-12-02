using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class VocabularyAnswerRepository : IVocabularyAnswerService
    {
        private readonly AppDbContext _db;

        public VocabularyAnswerRepository(AppDbContext db) => _db = db;

        public VocabularyAnswerRepository()
        {
        }

        public async Task<List<VocabularyAnswerDto>> GetAllAsync()
        {
            return await _db.VocabularyAnswers
                .AsNoTracking()
                .Select(a => new VocabularyAnswerDto(
                    a.Id, a.SubmissionId, a.ItemId, a.GivenText, a.IsCorrect))
                .ToListAsync();
        }

        public async Task<VocabularyAnswerDto?> GetByIdAsync(int id)
        {
            var a = await _db.VocabularyAnswers.FindAsync(id);
            return a is null ? null : new VocabularyAnswerDto(
                a.Id, a.SubmissionId, a.ItemId, a.GivenText, a.IsCorrect);
        }

        public async Task<VocabularyAnswerDto> CreateAsync(int submissionId, int itemId, string givenText, bool isCorrect)
        {
            var entity = new VocabularyAnswerEntity
            {
                SubmissionId = submissionId,
                ItemId = itemId,
                GivenText = givenText,
                IsCorrect = isCorrect
            };
            _db.VocabularyAnswers.Add(entity);
            await _db.SaveChangesAsync();
            return new VocabularyAnswerDto(
                entity.Id, entity.SubmissionId, entity.ItemId, entity.GivenText, entity.IsCorrect);
        }
    }
}
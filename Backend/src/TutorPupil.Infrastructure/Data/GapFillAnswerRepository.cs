using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class GapFillAnswerRepository : IGapFillAnswerService
    {
        private readonly AppDbContext _db;

        public GapFillAnswerRepository(AppDbContext db) => _db = db;

        public GapFillAnswerRepository()
        {
        }

        public async Task<List<GapFillAnswerDto>> GetAllAsync()
        {
            return await _db.GapFillAnswers
                .AsNoTracking()
                .Select(a => new GapFillAnswerDto(
                    a.Id, a.SubmissionId, a.BlankId, a.GivenText, a.IsCorrect))
                .ToListAsync();
        }

        public async Task<GapFillAnswerDto?> GetByIdAsync(int id)
        {
            var a = await _db.GapFillAnswers.FindAsync(id);
            return a is null ? null : new GapFillAnswerDto(
                a.Id, a.SubmissionId, a.BlankId, a.GivenText, a.IsCorrect);
        }

        public async Task<GapFillAnswerDto> CreateAsync(int submissionId, int blankId, string givenText, bool isCorrect)
        {
            var entity = new GapFillAnswerEntity
            {
                SubmissionId = submissionId,
                BlankId = blankId,
                GivenText = givenText,
                IsCorrect = isCorrect
            };
            _db.GapFillAnswers.Add(entity);
            await _db.SaveChangesAsync();
            return new GapFillAnswerDto(
                entity.Id, entity.SubmissionId, entity.BlankId, entity.GivenText, entity.IsCorrect);
        }
    }
}
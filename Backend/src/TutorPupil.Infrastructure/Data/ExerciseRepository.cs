using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class ExerciseRepository : IExerciseService
    {
        private const int CurrentSchemaVersion = 1;

        private readonly AppDbContext _db;

        public ExerciseRepository(AppDbContext db) => _db = db;

        public async Task<List<ExerciseDto>> GetByUserIdAsync(int userId, string? type, bool includeArchived)
        {
            var query = _db.Exercises
                .AsNoTracking()
                .Where(e => e.Tutor.UserId == userId);

            if (!string.IsNullOrWhiteSpace(type))
            {
                query = query.Where(e => e.Type == type);
            }

            if (!includeArchived)
            {
                query = query.Where(e => !e.IsArchived);
            }

            return await query
                .OrderByDescending(e => e.CreatedAt)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived))
                .ToListAsync();
        }

        public async Task<ExerciseDetailDto?> GetDetailAsync(int userId, int exerciseId)
        {
            var exercise = await _db.Exercises
                .AsNoTracking()
                .Where(e => e.Id == exerciseId && e.Tutor.UserId == userId)
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived))
                .FirstOrDefaultAsync();

            if (exercise is null)
            {
                return null;
            }

            List<VocabularyItemDto>? vocabularyItems = null;
            List<GapFillItemDto>? gapFillItems = null;
            List<GapFillBlankDto>? gapFillBlanks = null;
            List<SentenceBuildItemDto>? sentenceBuildItems = null;
            List<SentenceBuildWordDto>? sentenceBuildWords = null;

            switch (exercise.Type)
            {
                case ExerciseTypes.Vocabulary:
                    vocabularyItems = await _db.VocabularyItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new VocabularyItemDto(
                            i.Id, i.ExerciseId, i.Order, i.Word, i.Translation,
                            i.ImageMediaFileId, i.ExternalImageUrl))
                        .ToListAsync();
                    break;

                case ExerciseTypes.GapFill:
                    gapFillItems = await _db.GapFillItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new GapFillItemDto(i.Id, i.ExerciseId, i.Order, i.Text))
                        .ToListAsync();

                    gapFillBlanks = await _db.GapFillBlanks
                        .AsNoTracking()
                        .Where(b => b.Item.ExerciseId == exerciseId)
                        .OrderBy(b => b.Item.Order)
                        .ThenBy(b => b.Position)
                        .Select(b => new GapFillBlankDto(b.Id, b.ItemId, b.Position, b.AcceptedAnswers))
                        .ToListAsync();
                    break;

                case ExerciseTypes.SentenceBuild:
                    sentenceBuildItems = await _db.SentenceBuildItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new SentenceBuildItemDto(i.Id, i.ExerciseId, i.Order, i.Translation))
                        .ToListAsync();

                    sentenceBuildWords = await _db.SentenceBuildWords
                        .AsNoTracking()
                        .Where(w => w.Item.ExerciseId == exerciseId)
                        .OrderBy(w => w.Item.Order)
                        .ThenBy(w => w.BankOrder)
                        .Select(w => new SentenceBuildWordDto(
                            w.Id, w.ItemId, w.Word, w.BankOrder, w.AnswerPosition))
                        .ToListAsync();
                    break;
            }

            return new ExerciseDetailDto(
                exercise,
                vocabularyItems,
                gapFillItems,
                gapFillBlanks,
                sentenceBuildItems,
                sentenceBuildWords);
        }

        public async Task<ExerciseDto?> CreateVocabularyAsync(int userId, CreateVocabularyExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return null;
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.Vocabulary, request.Title);

            var order = 0;
            foreach (var item in request.Items)
            {
                exercise.VocabularyItems.Add(new VocabularyItemEntity
                {
                    Order = ++order,
                    Word = item.Word.Trim(),
                    Translation = item.Translation.Trim(),
                    ImageMediaFileId = item.ImageMediaFileId,
                    ExternalImageUrl = string.IsNullOrWhiteSpace(item.ExternalImageUrl)
                        ? null
                        : item.ExternalImageUrl.Trim()
                });
            }

            return await SaveAsync(exercise);
        }

        public async Task<ExerciseDto?> CreateGapFillAsync(int userId, CreateGapFillExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return null;
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.GapFill, request.Title);

            var order = 0;
            foreach (var item in request.Items)
            {
                var entity = new GapFillItemEntity
                {
                    Order = ++order,
                    Text = item.Text.Trim()
                };

                var position = 0;
                foreach (var blank in item.Blanks)
                {
                    entity.Blanks.Add(new GapFillBlankEntity
                    {
                        Position = ++position,
                        AcceptedAnswers = JsonSerializer.Serialize(
                            blank.AcceptedAnswers.Select(a => a.Trim()))
                    });
                }

                exercise.GapFillItems.Add(entity);
            }

            return await SaveAsync(exercise);
        }

        public async Task<ExerciseDto?> CreateSentenceBuildAsync(int userId, CreateSentenceBuildExerciseRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return null;
            }

            var exercise = NewExercise(tutorId.Value, ExerciseTypes.SentenceBuild, request.Title);

            var order = 0;
            foreach (var item in request.Items)
            {
                var entity = new SentenceBuildItemEntity
                {
                    Order = ++order,
                    Translation = item.Translation.Trim()
                };

                var bankOrder = 0;
                foreach (var word in item.Words)
                {
                    entity.Words.Add(new SentenceBuildWordEntity
                    {
                        Word = word.Word.Trim(),
                        BankOrder = ++bankOrder,
                        AnswerPosition = word.AnswerPosition
                    });
                }

                exercise.SentenceBuildItems.Add(entity);
            }

            return await SaveAsync(exercise);
        }

        public Task<ServiceResult<ExerciseDto>> UpdateVocabularyAsync(
            int userId, int exerciseId, CreateVocabularyExerciseRequest request) =>
            Task.FromResult(ServiceResult<ExerciseDto>.NotImplemented(
                "Редактирование упражнений ещё не реализовано."));

        public Task<ServiceResult<ExerciseDto>> UpdateGapFillAsync(
            int userId, int exerciseId, CreateGapFillExerciseRequest request) =>
            Task.FromResult(ServiceResult<ExerciseDto>.NotImplemented(
                "Редактирование упражнений ещё не реализовано."));

        public Task<ServiceResult<ExerciseDto>> UpdateSentenceBuildAsync(
            int userId, int exerciseId, CreateSentenceBuildExerciseRequest request) =>
            Task.FromResult(ServiceResult<ExerciseDto>.NotImplemented(
                "Редактирование упражнений ещё не реализовано."));

        public Task<ServiceResult> ArchiveAsync(int userId, int exerciseId) =>
            Task.FromResult(ServiceResult.NotImplemented(
                "Архивация упражнений ещё не реализована."));

        public Task<ServiceResult> UnarchiveAsync(int userId, int exerciseId) =>
            Task.FromResult(ServiceResult.NotImplemented(
                "Возврат из архива ещё не реализован."));

        private async Task<int?> ResolveTutorIdAsync(int userId) =>
            await _db.Tutors
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

        private static ExerciseEntity NewExercise(int tutorId, string type, string title)
        {
            var now = DateTime.UtcNow;

            return new ExerciseEntity
            {
                TutorId = tutorId,
                Type = type,
                SchemaVersion = CurrentSchemaVersion,
                Title = title.Trim(),
                CreatedAt = now,
                UpdatedAt = now
            };
        }

        private async Task<ExerciseDto> SaveAsync(ExerciseEntity exercise)
        {
            _db.Exercises.Add(exercise);
            await _db.SaveChangesAsync();

            return MapHeader(exercise);
        }

        private static ExerciseDto MapHeader(ExerciseEntity e) =>
            new(e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived);
    }
}

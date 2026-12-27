using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class PupilExerciseRepository : IPupilExerciseService
    {
        private readonly AppDbContext _db;

        public PupilExerciseRepository(AppDbContext db) => _db = db;

        public async Task<ServiceResult<List<PupilAssignmentListItemDto>>> GetAssignmentsAsync(int userId)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return ServiceResult<List<PupilAssignmentListItemDto>>.Forbidden(
                    "Учётная запись не привязана к ученику.");
            }

            var assignments = await VisibleAssignments(pupilId.Value)
                .AsNoTracking()
                .Include(a => a.Exercise)
                .OrderByDescending(a => a.AssignedAt)
                .ToListAsync();

            var items = new List<PupilAssignmentListItemDto>(assignments.Count);
            foreach (var assignment in assignments)
            {
                var submissions = await _db.Submissions
                    .AsNoTracking()
                    .Where(s => s.AssignmentId == assignment.Id && s.PupilId == pupilId.Value)
                    .ToListAsync();
                var submitted = submissions.Where(s => s.SubmittedAt.HasValue).ToList();

                items.Add(new PupilAssignmentListItemDto(
                    assignment.Id,
                    assignment.ExerciseId,
                    assignment.Exercise.Title,
                    assignment.Exercise.Type,
                    assignment.Exercise.SchemaVersion,
                    assignment.AssignedAt,
                    assignment.DueAt,
                    assignment.IsLocked,
                    submissions.Count,
                    submitted.Count == 0 ? null : submitted.Max(s => (int?)s.Score),
                    await CountExerciseItemsAsync(assignment.Exercise),
                    submitted.OrderByDescending(s => s.SubmittedAt)
                        .Select(s => s.SubmittedAt).FirstOrDefault()));
            }

            return ServiceResult<List<PupilAssignmentListItemDto>>.Ok(items);
        }

        public async Task<ServiceResult<TakePublicAssignmentDto>> TakePublicAsync(int userId, int exerciseId)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return ServiceResult<TakePublicAssignmentDto>.Forbidden(
                    "Учётная запись не привязана к ученику.");
            }

            var exercise = await _db.Exercises
                .AsNoTracking()
                .Where(e => e.Id == exerciseId && e.IsPublic && !e.IsArchived)
                .Select(e => new { e.Id, e.TutorId })
                .FirstOrDefaultAsync();
            if (exercise is null)
            {
                return ServiceResult<TakePublicAssignmentDto>.NotFound("Общедоступное упражнение не найдено.");
            }

            var existing = await _db.Assignments
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.ExerciseId == exerciseId
                    && a.PupilId == pupilId.Value
                    && a.IsSelfAssigned);
            if (existing is not null)
            {
                return ServiceResult<TakePublicAssignmentDto>.Ok(
                    new TakePublicAssignmentDto(MapAssignment(existing), false));
            }

            var now = DateTime.UtcNow;
            var entity = new AssignmentEntity
            {
                ExerciseId = exerciseId,
                TutorId = exercise.TutorId,
                PupilId = pupilId.Value,
                GroupId = null,
                AssignedAt = now,
                IsLocked = false,
                IsSelfAssigned = true
            };
            _db.Assignments.Add(entity);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                _db.Entry(entity).State = EntityState.Detached;
                var raced = await _db.Assignments
                    .AsNoTracking()
                    .FirstOrDefaultAsync(a => a.ExerciseId == exerciseId
                        && a.PupilId == pupilId.Value
                        && a.IsSelfAssigned);
                if (raced is null)
                {
                    throw;
                }

                return ServiceResult<TakePublicAssignmentDto>.Ok(
                    new TakePublicAssignmentDto(MapAssignment(raced), false));
            }

            return ServiceResult<TakePublicAssignmentDto>.Ok(
                new TakePublicAssignmentDto(MapAssignment(entity), true));
        }

        public async Task<ServiceResult<PupilAssignmentDetailDto>> GetAssignmentAsync(int userId, int assignmentId)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return ServiceResult<PupilAssignmentDetailDto>.Forbidden(
                    "Учётная запись не привязана к ученику.");
            }

            var assignment = await VisibleAssignments(pupilId.Value)
                .AsNoTracking()
                .Include(a => a.Exercise)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);
            if (assignment is null)
            {
                return ServiceResult<PupilAssignmentDetailDto>.NotFound("Выдача не найдена.");
            }

            var exercise = await ExerciseContentMapper.MapDetailAsync(
                _db, assignment.ExerciseId, MapExerciseHeader(assignment.Exercise));

            return ServiceResult<PupilAssignmentDetailDto>.Ok(
                new PupilAssignmentDetailDto(MapAssignment(assignment), exercise));
        }

        public async Task<ServiceResult<SubmissionResultDto>> SubmitVocabularyAsync(
            int userId, int assignmentId, SubmitVocabularyRequest request)
        {
            var (error, assignment, pupilId, attemptNumber, now) = await PrepareSubmissionAsync(
                userId, assignmentId, ExerciseTypes.Vocabulary);
            if (error is not null)
            {
                return error;
            }

            var current = assignment!;
            var itemIds = request.Answers.Select(a => a.ItemId).ToList();
            if (itemIds.Count != itemIds.Distinct().Count())
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Одно слово указано несколько раз.");
            }

            var items = await _db.VocabularyItems
                .AsNoTracking()
                .Where(i => i.ExerciseId == current.ExerciseId && itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id);
            if (items.Count != itemIds.Count)
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Ответ относится к другому упражнению.");
            }

            var answers = new List<VocabularyAnswerEntity>();
            var checks = new List<AnswerCheckDto>();
            foreach (var answer in request.Answers)
            {
                var given = answer.GivenText.Trim();
                var correct = string.Equals(
                    given, items[answer.ItemId].Translation.Trim(), StringComparison.OrdinalIgnoreCase);

                answers.Add(new VocabularyAnswerEntity
                {
                    ItemId = answer.ItemId,
                    GivenText = given,
                    IsCorrect = correct
                });
                checks.Add(new AnswerCheckDto(answer.ItemId, given, correct));
            }

            return await SaveSubmissionAsync(
                current, pupilId, attemptNumber, now, answers, checks,
                (a, s) => a.Submission = s);
        }

        public async Task<ServiceResult<SubmissionResultDto>> SubmitGapFillAsync(
            int userId, int assignmentId, SubmitGapFillRequest request)
        {
            var (error, assignment, pupilId, attemptNumber, now) = await PrepareSubmissionAsync(
                userId, assignmentId, ExerciseTypes.GapFill);
            if (error is not null)
            {
                return error;
            }

            var current = assignment!;
            var blankIds = request.Answers.Select(a => a.BlankId).ToList();
            if (blankIds.Count != blankIds.Distinct().Count())
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Один пропуск указан несколько раз.");
            }

            var blanks = await _db.GapFillBlanks
                .AsNoTracking()
                .Where(b => b.Item.ExerciseId == current.ExerciseId && blankIds.Contains(b.Id))
                .ToDictionaryAsync(b => b.Id);
            if (blanks.Count != blankIds.Count)
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Ответ относится к другому упражнению.");
            }

            var answers = new List<GapFillAnswerEntity>();
            var checks = new List<AnswerCheckDto>();
            foreach (var answer in request.Answers)
            {
                var given = answer.GivenText.Trim();
                var accepted = JsonSerializer.Deserialize<List<string>>(blanks[answer.BlankId].AcceptedAnswers)
                    ?? new List<string>();
                var correct = accepted.Any(a =>
                    string.Equals(given, a.Trim(), StringComparison.OrdinalIgnoreCase));

                answers.Add(new GapFillAnswerEntity
                {
                    BlankId = answer.BlankId,
                    GivenText = given,
                    IsCorrect = correct
                });
                checks.Add(new AnswerCheckDto(answer.BlankId, given, correct));
            }

            return await SaveSubmissionAsync(
                current, pupilId, attemptNumber, now, answers, checks,
                (a, s) => a.Submission = s);
        }

        public async Task<ServiceResult<SubmissionResultDto>> SubmitSentenceBuildAsync(
            int userId, int assignmentId, SubmitSentenceBuildRequest request)
        {
            var (error, assignment, pupilId, attemptNumber, now) = await PrepareSubmissionAsync(
                userId, assignmentId, ExerciseTypes.SentenceBuild);
            if (error is not null)
            {
                return error;
            }

            var current = assignment!;
            var itemIds = request.Answers.Select(a => a.ItemId).ToList();
            if (itemIds.Count != itemIds.Distinct().Count())
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Одно предложение указано несколько раз.");
            }

            var items = await _db.SentenceBuildItems
                .AsNoTracking()
                .Include(i => i.Words)
                .Where(i => i.ExerciseId == current.ExerciseId && itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id);
            if (items.Count != itemIds.Count)
            {
                return ServiceResult<SubmissionResultDto>.Conflict("Ответ относится к другому упражнению.");
            }

            var answers = new List<SentenceBuildAnswerEntity>();
            var checks = new List<AnswerCheckDto>();
            foreach (var answer in request.Answers)
            {
                var item = items[answer.ItemId];
                if (answer.SelectedWordIds.Count != answer.SelectedWordIds.Distinct().Count())
                {
                    return ServiceResult<SubmissionResultDto>.Conflict("Слово выбрано несколько раз.");
                }

                var selectedWords = new List<SentenceBuildWordEntity>();
                foreach (var wordId in answer.SelectedWordIds)
                {
                    var word = item.Words.FirstOrDefault(w => w.Id == wordId);
                    if (word is null)
                    {
                        return ServiceResult<SubmissionResultDto>.Conflict(
                            "Выбранное слово не относится к предложению.");
                    }

                    selectedWords.Add(word);
                }

                var correctOrder = item.Words
                    .Where(w => w.AnswerPosition.HasValue)
                    .OrderBy(w => w.AnswerPosition!.Value)
                    .Select(w => w.Id)
                    .ToList();
                var correct = answer.SelectedWordIds.SequenceEqual(correctOrder);

                answers.Add(new SentenceBuildAnswerEntity
                {
                    ItemId = answer.ItemId,
                    SelectedWordIds = JsonSerializer.Serialize(answer.SelectedWordIds),
                    IsCorrect = correct
                });
                checks.Add(new AnswerCheckDto(
                    answer.ItemId, string.Join(" ", selectedWords.Select(w => w.Word)), correct));
            }

            return await SaveSubmissionAsync(
                current, pupilId, attemptNumber, now, answers, checks,
                (a, s) => a.Submission = s);
        }

        public async Task<ServiceResult<List<SubmissionResultDto>>> GetSubmissionsAsync(int userId, int assignmentId)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return ServiceResult<List<SubmissionResultDto>>.Forbidden(
                    "Учётная запись не привязана к ученику.");
            }

            var assignment = await VisibleAssignments(pupilId.Value)
                .AsNoTracking()
                .Include(a => a.Exercise)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);
            if (assignment is null)
            {
                return ServiceResult<List<SubmissionResultDto>>.NotFound("Выдача не найдена.");
            }

            var submissions = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.AssignmentId == assignmentId && s.PupilId == pupilId.Value)
                .OrderBy(s => s.AttemptNumber)
                .ToListAsync();

            var results = new List<SubmissionResultDto>(submissions.Count);
            foreach (var submission in submissions)
            {
                submission.Assignment = assignment;
                var checks = await GetAnswerChecksAsync(submission);
                results.Add(new SubmissionResultDto(
                    MapSubmission(submission), IsLate(assignment, submission.SubmittedAt), checks));
            }

            return ServiceResult<List<SubmissionResultDto>>.Ok(results);
        }

        public async Task<ServiceResult<SubmissionResultDto>> GetSubmissionAsync(int userId, int submissionId)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return ServiceResult<SubmissionResultDto>.Forbidden(
                    "Учётная запись не привязана к ученику.");
            }

            var submission = await _db.Submissions
                .AsNoTracking()
                .Include(s => s.Assignment)
                    .ThenInclude(a => a.Exercise)
                .FirstOrDefaultAsync(s => s.Id == submissionId
                    && s.PupilId == pupilId.Value
                    && VisibleAssignments(pupilId.Value).Any(a => a.Id == s.AssignmentId));
            if (submission is null)
            {
                return ServiceResult<SubmissionResultDto>.NotFound("Попытка не найдена.");
            }

            var checks = await GetAnswerChecksAsync(submission);
            return ServiceResult<SubmissionResultDto>.Ok(new SubmissionResultDto(
                MapSubmission(submission), IsLate(submission.Assignment, submission.SubmittedAt), checks));
        }

        private async Task<int?> ResolvePupilIdAsync(int userId) =>
            await _db.Pupils
                .Where(p => p.UserId == userId)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync();

        private IQueryable<AssignmentEntity> VisibleAssignments(int pupilId) =>
            _db.Assignments.Where(a =>
                (a.PupilId == pupilId &&
                 _db.TutorStudentLinks.Any(l =>
                     l.TutorId == a.TutorId && l.PupilId == pupilId && l.IsActive))
                || (a.PupilId == pupilId && a.IsSelfAssigned)
                || _db.GroupMembers.Any(m => m.PupilId == pupilId && m.GroupId == a.GroupId));

        private Task<AssignmentEntity?> GetVisibleAssignmentAsync(int pupilId, int assignmentId) =>
            VisibleAssignments(pupilId)
                .Include(a => a.Exercise)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

        private async Task<(ServiceResult<SubmissionResultDto>? Error, AssignmentEntity? Assignment,
            int PupilId, int AttemptNumber, DateTime Now)> PrepareSubmissionAsync(
                int userId, int assignmentId, string expectedType)
        {
            var pupilId = await ResolvePupilIdAsync(userId);
            if (pupilId is null)
            {
                return (ServiceResult<SubmissionResultDto>.Forbidden(
                    "Учётная запись не привязана к ученику."), null, 0, 0, default);
            }

            var assignment = await GetVisibleAssignmentAsync(pupilId.Value, assignmentId);
            if (assignment is null)
            {
                return (ServiceResult<SubmissionResultDto>.NotFound("Выдача не найдена."),
                    null, 0, 0, default);
            }

            if (assignment.Exercise.Type != expectedType)
            {
                return (ServiceResult<SubmissionResultDto>.Conflict("Тип упражнения не совпадает."),
                    null, 0, 0, default);
            }

            var lastAttempt = await _db.Submissions
                .AsNoTracking()
                .Where(s => s.AssignmentId == assignmentId && s.PupilId == pupilId.Value)
                .Select(s => (int?)s.AttemptNumber)
                .MaxAsync();
            var attemptNumber = (lastAttempt ?? 0) + 1;

            return (null, assignment, pupilId.Value, attemptNumber, DateTime.UtcNow);
        }

        private async Task<ServiceResult<SubmissionResultDto>> SaveSubmissionAsync<TAnswer>(
            AssignmentEntity assignment,
            int pupilId,
            int attemptNumber,
            DateTime now,
            List<TAnswer> answers,
            List<AnswerCheckDto> checks,
            Action<TAnswer, SubmissionEntity> setSubmission)
            where TAnswer : class
        {
            var submission = new SubmissionEntity
            {
                AssignmentId = assignment.Id,
                PupilId = pupilId,
                AttemptNumber = attemptNumber,
                Status = "Submitted",
                Score = answers.Count(a => IsCorrect(a)),
                MaxScore = await CountExerciseItemsAsync(assignment.Exercise),
                StartedAt = now,
                SubmittedAt = now
            };

            foreach (var answer in answers)
            {
                setSubmission(answer, submission);
            }

            assignment.IsLocked = true;
            _db.Submissions.Add(submission);
            _db.AddRange(answers);
            await _db.SaveChangesAsync();

            return ServiceResult<SubmissionResultDto>.Ok(new SubmissionResultDto(
                MapSubmission(submission), IsLate(assignment, now), checks));
        }

        private static bool IsCorrect<TAnswer>(TAnswer answer) => answer switch
        {
            VocabularyAnswerEntity vocabulary => vocabulary.IsCorrect,
            GapFillAnswerEntity gapFill => gapFill.IsCorrect,
            SentenceBuildAnswerEntity sentenceBuild => sentenceBuild.IsCorrect,
            _ => false
        };

        private async Task<IReadOnlyList<AnswerCheckDto>> GetAnswerChecksAsync(SubmissionEntity submission)
        {
            switch (submission.Assignment.Exercise.Type)
            {
                case ExerciseTypes.Vocabulary:
                    return await _db.VocabularyAnswers
                        .AsNoTracking()
                        .Where(a => a.SubmissionId == submission.Id)
                        .OrderBy(a => a.Id)
                        .Select(a => new AnswerCheckDto(a.ItemId, a.GivenText, a.IsCorrect))
                        .ToListAsync();

                case ExerciseTypes.GapFill:
                    return await _db.GapFillAnswers
                        .AsNoTracking()
                        .Where(a => a.SubmissionId == submission.Id)
                        .OrderBy(a => a.Id)
                        .Select(a => new AnswerCheckDto(a.BlankId, a.GivenText, a.IsCorrect))
                        .ToListAsync();

                case ExerciseTypes.SentenceBuild:
                    var stored = await _db.SentenceBuildAnswers
                        .AsNoTracking()
                        .Where(a => a.SubmissionId == submission.Id)
                        .OrderBy(a => a.Id)
                        .ToListAsync();
                    var wordIds = stored
                        .SelectMany(a => JsonSerializer.Deserialize<List<int>>(a.SelectedWordIds) ?? new List<int>())
                        .Distinct()
                        .ToList();
                    var words = await _db.SentenceBuildWords
                        .AsNoTracking()
                        .Where(w => wordIds.Contains(w.Id))
                        .ToDictionaryAsync(w => w.Id, w => w.Word);

                    return stored.Select(a => new AnswerCheckDto(
                        a.ItemId,
                        string.Join(" ", (JsonSerializer.Deserialize<List<int>>(a.SelectedWordIds) ?? new List<int>())
                            .Select(id => words.GetValueOrDefault(id, string.Empty))),
                        a.IsCorrect)).ToList();

                default:
                    return Array.Empty<AnswerCheckDto>();
            }
        }

        private async Task<int> CountExerciseItemsAsync(ExerciseEntity exercise) =>
            exercise.Type switch
            {
                ExerciseTypes.Vocabulary => await _db.VocabularyItems
                    .AsNoTracking().CountAsync(i => i.ExerciseId == exercise.Id),
                ExerciseTypes.GapFill => await _db.GapFillBlanks
                    .AsNoTracking().CountAsync(b => b.Item.ExerciseId == exercise.Id),
                ExerciseTypes.SentenceBuild => await _db.SentenceBuildItems
                    .AsNoTracking().CountAsync(i => i.ExerciseId == exercise.Id),
                _ => 0
            };

        private static bool IsLate(AssignmentEntity assignment, DateTime? submittedAt) =>
            assignment.DueAt.HasValue && submittedAt > assignment.DueAt;

        private static AssignmentDto MapAssignment(AssignmentEntity a) =>
            new(a.Id, a.ExerciseId, a.TutorId, a.GroupId, a.PupilId, a.AssignedAt, a.DueAt, a.IsLocked);

        private static ExerciseDto MapExerciseHeader(ExerciseEntity e) =>
            new(e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                e.SourceLanguage, e.TargetLanguage, e.IsPublic);

        private static SubmissionDto MapSubmission(SubmissionEntity s) =>
            new(s.Id, s.AssignmentId, s.PupilId, s.AttemptNumber, s.Score, s.MaxScore,
                s.Status, s.StartedAt, s.SubmittedAt);
    }
}

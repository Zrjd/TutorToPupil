using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Infrastructure.Data
{
    public partial class ExerciseRepository
    {
        public async Task<ServiceResult<ExerciseTestResultDto>> TestVocabularyAsync(
            int userId, int exerciseId, SubmitVocabularyRequest request)
        {
            var (error, detail) = await LoadTestExerciseAsync(userId, exerciseId, ExerciseTypes.Vocabulary);
            if (error is not null)
            {
                return error;
            }

            return ToTestResult(ExerciseAnswerGrader.GradeVocabulary(detail!, request));
        }

        public async Task<ServiceResult<ExerciseTestResultDto>> TestGapFillAsync(
            int userId, int exerciseId, SubmitGapFillRequest request)
        {
            var (error, detail) = await LoadTestExerciseAsync(userId, exerciseId, ExerciseTypes.GapFill);
            if (error is not null)
            {
                return error;
            }

            return ToTestResult(ExerciseAnswerGrader.GradeGapFill(detail!, request));
        }

        public async Task<ServiceResult<ExerciseTestResultDto>> TestSentenceBuildAsync(
            int userId, int exerciseId, SubmitSentenceBuildRequest request)
        {
            var (error, detail) = await LoadTestExerciseAsync(userId, exerciseId, ExerciseTypes.SentenceBuild);
            if (error is not null)
            {
                return error;
            }

            return ToTestResult(ExerciseAnswerGrader.GradeSentenceBuild(detail!, request));
        }

        private async Task<(ServiceResult<ExerciseTestResultDto>? Error, ExerciseDetailDto? Detail)>
            LoadTestExerciseAsync(int userId, int exerciseId, string expectedType)
        {
            var tutorLinked = await _db.Tutors.AnyAsync(t => t.UserId == userId);
            if (!tutorLinked)
            {
                return (ServiceResult<ExerciseTestResultDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю."), null);
            }

            var exercise = await _db.Exercises
                .AsNoTracking()
                .Where(e => e.Id == exerciseId
                    && (e.Tutor.UserId == userId || (e.IsPublic && !e.IsArchived)))
                .Select(e => new ExerciseDto(
                        e.Id, e.TutorId, e.Type, e.SchemaVersion, e.Title, e.CreatedAt, e.UpdatedAt, e.IsArchived,
                        e.SourceLanguage, e.TargetLanguage, e.IsPublic))
                .FirstOrDefaultAsync();

            if (exercise is null)
            {
                return (ServiceResult<ExerciseTestResultDto>.NotFound("Упражнение не найдено."), null);
            }

            if (exercise.Type != expectedType)
            {
                return (ServiceResult<ExerciseTestResultDto>.Conflict("Тип упражнения не совпадает."), null);
            }

            var detail = await ExerciseContentMapper.MapDetailAsync(_db, exerciseId, exercise);
            return (null, detail);
        }

        private static ServiceResult<ExerciseTestResultDto> ToTestResult(
            ServiceResult<ExerciseGrade> graded)
        {
            if (!graded.IsSuccess)
            {
                return ServiceResult<ExerciseTestResultDto>.Fail(graded.Error!.Value, graded.Detail!);
            }

            var grade = graded.Value!;
            return ServiceResult<ExerciseTestResultDto>.Ok(
                new ExerciseTestResultDto(grade.Score, grade.MaxScore, grade.Answers));
        }
    }
}

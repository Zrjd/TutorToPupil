using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Infrastructure.Data
{
    public class PupilExerciseRepository : IPupilExerciseService
    {
        private const string NotReady = "Работа ученика с упражнениями ещё не реализована.";

        public Task<ServiceResult<List<PupilAssignmentListItemDto>>> GetAssignmentsAsync(int userId) =>
            Task.FromResult(ServiceResult<List<PupilAssignmentListItemDto>>.NotImplemented(NotReady));

        public Task<ServiceResult<PupilAssignmentDetailDto>> GetAssignmentAsync(int userId, int assignmentId) =>
            Task.FromResult(ServiceResult<PupilAssignmentDetailDto>.NotImplemented(NotReady));

        public Task<ServiceResult<SubmissionResultDto>> SubmitVocabularyAsync(
            int userId, int assignmentId, SubmitVocabularyRequest request) =>
            Task.FromResult(ServiceResult<SubmissionResultDto>.NotImplemented(NotReady));

        public Task<ServiceResult<SubmissionResultDto>> SubmitGapFillAsync(
            int userId, int assignmentId, SubmitGapFillRequest request) =>
            Task.FromResult(ServiceResult<SubmissionResultDto>.NotImplemented(NotReady));

        public Task<ServiceResult<SubmissionResultDto>> SubmitSentenceBuildAsync(
            int userId, int assignmentId, SubmitSentenceBuildRequest request) =>
            Task.FromResult(ServiceResult<SubmissionResultDto>.NotImplemented(NotReady));

        public Task<ServiceResult<List<SubmissionResultDto>>> GetSubmissionsAsync(int userId, int assignmentId) =>
            Task.FromResult(ServiceResult<List<SubmissionResultDto>>.NotImplemented(NotReady));

        public Task<ServiceResult<SubmissionResultDto>> GetSubmissionAsync(int userId, int submissionId) =>
            Task.FromResult(ServiceResult<SubmissionResultDto>.NotImplemented(NotReady));
    }
}

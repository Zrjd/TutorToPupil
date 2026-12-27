using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IPupilExerciseService
{
    Task<ServiceResult<AssignmentDto>> TakePublicAsync(int exerciseId, CancellationToken ct = default);
    Task<ServiceResult<List<PupilAssignmentListItemDto>>> GetAssignmentsAsync(CancellationToken ct = default);
    Task<ServiceResult<PupilAssignmentDetailDto>> GetAssignmentAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<SubmissionResultDto>> SubmitVocabularyAsync(int assignmentId, SubmitVocabularyRequest request, CancellationToken ct = default);
    Task<ServiceResult<SubmissionResultDto>> SubmitGapFillAsync(int assignmentId, SubmitGapFillRequest request, CancellationToken ct = default);
    Task<ServiceResult<SubmissionResultDto>> SubmitSentenceBuildAsync(int assignmentId, SubmitSentenceBuildRequest request, CancellationToken ct = default);
    Task<ServiceResult<List<SubmissionResultDto>>> GetSubmissionsAsync(int assignmentId, CancellationToken ct = default);
    Task<ServiceResult<SubmissionResultDto>> GetSubmissionAsync(int submissionId, CancellationToken ct = default);
}
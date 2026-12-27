using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class PupilExerciseService : ApiClient, IPupilExerciseService
{
    public PupilExerciseService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<AssignmentDto>> TakePublicAsync(int exerciseId, CancellationToken ct = default) =>
        PostAsync<AssignmentDto>($"api/pupil/assignments/public/{exerciseId}", null, ct);

    public Task<ServiceResult<List<PupilAssignmentListItemDto>>> GetAssignmentsAsync(CancellationToken ct = default) =>
        GetAsync<List<PupilAssignmentListItemDto>>("api/pupil/assignments", ct);

    public Task<ServiceResult<PupilAssignmentDetailDto>> GetAssignmentAsync(int id, CancellationToken ct = default) =>
        GetAsync<PupilAssignmentDetailDto>($"api/pupil/assignments/{id}", ct);

    public Task<ServiceResult<SubmissionResultDto>> SubmitVocabularyAsync(int assignmentId, SubmitVocabularyRequest request, CancellationToken ct = default) =>
        PostAsync<SubmissionResultDto>($"api/pupil/assignments/{assignmentId}/submissions/vocabulary", request, ct);

    public Task<ServiceResult<SubmissionResultDto>> SubmitGapFillAsync(int assignmentId, SubmitGapFillRequest request, CancellationToken ct = default) =>
        PostAsync<SubmissionResultDto>($"api/pupil/assignments/{assignmentId}/submissions/gap-fill", request, ct);

    public Task<ServiceResult<SubmissionResultDto>> SubmitSentenceBuildAsync(int assignmentId, SubmitSentenceBuildRequest request, CancellationToken ct = default) =>
        PostAsync<SubmissionResultDto>($"api/pupil/assignments/{assignmentId}/submissions/sentence-build", request, ct);

    public Task<ServiceResult<List<SubmissionResultDto>>> GetSubmissionsAsync(int assignmentId, CancellationToken ct = default) =>
        GetAsync<List<SubmissionResultDto>>($"api/pupil/assignments/{assignmentId}/submissions", ct);

    public Task<ServiceResult<SubmissionResultDto>> GetSubmissionAsync(int submissionId, CancellationToken ct = default) =>
        GetAsync<SubmissionResultDto>($"api/pupil/submissions/{submissionId}", ct);
}
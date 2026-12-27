using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class ExerciseService : ApiClient, IExerciseService
{
    public ExerciseService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<ExerciseDto>>> GetMineAsync(string? type = null, bool includeArchived = false, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(type)) qs.Add($"type={Uri.EscapeDataString(type)}");
        if (includeArchived) qs.Add("includeArchived=true");
        var query = qs.Count > 0 ? "?" + string.Join("&", qs) : string.Empty;
        return GetAsync<List<ExerciseDto>>($"api/exercises{query}", ct);
    }

    public Task<ServiceResult<ExerciseDetailDto>> GetByIdAsync(int id, CancellationToken ct = default) =>
        GetAsync<ExerciseDetailDto>($"api/exercises/{id}", ct);

    public Task<ServiceResult<ExerciseDto>> CreateVocabularyAsync(CreateVocabularyExerciseRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseDto>("api/exercises/vocabulary", request, ct);

    public Task<ServiceResult<ExerciseDto>> CreateGapFillAsync(CreateGapFillExerciseRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseDto>("api/exercises/gap-fill", request, ct);

    public Task<ServiceResult<ExerciseDto>> CreateSentenceBuildAsync(CreateSentenceBuildExerciseRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseDto>("api/exercises/sentence-build", request, ct);

    public Task<ServiceResult<ExerciseDto>> UpdateVocabularyAsync(int id, CreateVocabularyExerciseRequest request, CancellationToken ct = default) =>
        PutAsync<ExerciseDto>($"api/exercises/vocabulary/{id}", request, ct);

    public Task<ServiceResult<ExerciseDto>> UpdateGapFillAsync(int id, CreateGapFillExerciseRequest request, CancellationToken ct = default) =>
        PutAsync<ExerciseDto>($"api/exercises/gap-fill/{id}", request, ct);

    public Task<ServiceResult<ExerciseDto>> UpdateSentenceBuildAsync(int id, CreateSentenceBuildExerciseRequest request, CancellationToken ct = default) =>
        PutAsync<ExerciseDto>($"api/exercises/sentence-build/{id}", request, ct);

    public Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/exercises/{id}/archive", ct);

    public Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/exercises/{id}/unarchive", ct);

    public Task<ServiceResult> PublishAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/exercises/{id}/publish", ct);

    public Task<ServiceResult> UnpublishAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/exercises/{id}/unpublish", ct);

    public Task<ServiceResult<List<ExerciseDto>>> GetPublicAsync(string? type = null, string? query = null, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(type)) qs.Add($"type={Uri.EscapeDataString(type)}");
        if (!string.IsNullOrWhiteSpace(query)) qs.Add($"query={Uri.EscapeDataString(query)}");
        var suffix = qs.Count > 0 ? "?" + string.Join("&", qs) : string.Empty;
        return GetAsync<List<ExerciseDto>>($"api/public/exercises{suffix}", ct);
    }

    public Task<ServiceResult<ExerciseDetailDto>> GetPublicDetailAsync(int id, CancellationToken ct = default) =>
        GetAsync<ExerciseDetailDto>($"api/public/exercises/{id}", ct);

    public Task<ServiceResult<ExerciseTestResultDto>> TestVocabularyAsync(int id, SubmitVocabularyRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseTestResultDto>($"api/exercises/{id}/test/vocabulary", request, ct);

    public Task<ServiceResult<ExerciseTestResultDto>> TestGapFillAsync(int id, SubmitGapFillRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseTestResultDto>($"api/exercises/{id}/test/gap-fill", request, ct);

    public Task<ServiceResult<ExerciseTestResultDto>> TestSentenceBuildAsync(int id, SubmitSentenceBuildRequest request, CancellationToken ct = default) =>
        PostAsync<ExerciseTestResultDto>($"api/exercises/{id}/test/sentence-build", request, ct);
}
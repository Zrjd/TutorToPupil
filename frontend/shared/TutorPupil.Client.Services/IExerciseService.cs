using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IExerciseService
{
    Task<ServiceResult<List<ExerciseDto>>> GetMineAsync(string? type = null, bool includeArchived = false, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDetailDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> CreateVocabularyAsync(CreateVocabularyExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> CreateGapFillAsync(CreateGapFillExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> CreateSentenceBuildAsync(CreateSentenceBuildExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> UpdateVocabularyAsync(int id, CreateVocabularyExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> UpdateGapFillAsync(int id, CreateGapFillExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDto>> UpdateSentenceBuildAsync(int id, CreateSentenceBuildExerciseRequest request, CancellationToken ct = default);
    Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> PublishAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> UnpublishAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<List<ExerciseDto>>> GetPublicAsync(string? type = null, string? query = null, CancellationToken ct = default);
    Task<ServiceResult<ExerciseDetailDto>> GetPublicDetailAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<ExerciseTestResultDto>> TestVocabularyAsync(int id, SubmitVocabularyRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseTestResultDto>> TestGapFillAsync(int id, SubmitGapFillRequest request, CancellationToken ct = default);
    Task<ServiceResult<ExerciseTestResultDto>> TestSentenceBuildAsync(int id, SubmitSentenceBuildRequest request, CancellationToken ct = default);
}
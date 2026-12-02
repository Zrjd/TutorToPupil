using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class LessonService : ApiClient, ILessonService
{
    public LessonService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<LessonDto>>> GetAllAsync(CancellationToken ct = default) =>
        GetAsync<List<LessonDto>>("api/lessons", ct);

    public Task<ServiceResult<LessonDto>> CreateAsync(ScheduleLessonRequest request, CancellationToken ct = default) =>
        PostAsync<LessonDto>("api/lessons", request, ct);
}
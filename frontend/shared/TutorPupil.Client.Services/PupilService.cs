using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class PupilService : ApiClient, IPupilService
{
    public PupilService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<PupilDto>>> GetAllAsync(CancellationToken ct = default) =>
        GetAsync<List<PupilDto>>("api/pupil", ct);

    public Task<ServiceResult<PupilDto>> CreateAsync(CreatePupilRequest request, CancellationToken ct = default) =>
        PostAsync<PupilDto>("api/pupil", request, ct);
}
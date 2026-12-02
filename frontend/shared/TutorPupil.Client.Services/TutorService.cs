using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class TutorService : ApiClient, ITutorService
{
    public TutorService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<TutorDto>>> GetAllAsync(CancellationToken ct = default) =>
        GetAsync<List<TutorDto>>("api/tutors", ct);

    public Task<ServiceResult<TutorDto>> GetByIdAsync(int id, CancellationToken ct = default) =>
        GetAsync<TutorDto>($"api/tutors/{id}", ct);

    public Task<ServiceResult<TutorDto>> CreateAsync(CreateTutorRequest request, CancellationToken ct = default) =>
        PostAsync<TutorDto>("api/tutors", request, ct);
}
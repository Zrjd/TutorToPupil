using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface ITutorService
{
    Task<ServiceResult<List<TutorDto>>> GetAllAsync(CancellationToken ct = default);
    Task<ServiceResult<TutorDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<TutorDto>> CreateAsync(CreateTutorRequest request, CancellationToken ct = default);
}
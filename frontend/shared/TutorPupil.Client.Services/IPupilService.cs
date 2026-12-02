using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IPupilService
{
    Task<ServiceResult<List<PupilDto>>> GetAllAsync(CancellationToken ct = default);
    Task<ServiceResult<PupilDto>> CreateAsync(CreatePupilRequest request, CancellationToken ct = default);
}
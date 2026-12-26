using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Application.Services;

public interface ITutorAssignmentService
{
    Task<ServiceResult<AssignmentDto>> CreateIndividualAsync(
        int userId, CreateIndividualAssignmentRequest request);
}

using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface ILessonService
{
    Task<ServiceResult<List<LessonDto>>> GetAllAsync(CancellationToken ct = default);
    Task<ServiceResult<LessonDto>> CreateAsync(ScheduleLessonRequest request, CancellationToken ct = default);
}
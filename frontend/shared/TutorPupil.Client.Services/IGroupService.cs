using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IGroupService
{
    Task<ServiceResult<List<GroupDto>>> GetMineAsync(bool includeArchived = false, CancellationToken ct = default);
    Task<ServiceResult<GroupDetailDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<GroupDto>> CreateAsync(CreateGroupRequest request, CancellationToken ct = default);
    Task<ServiceResult<GroupDto>> UpdateAsync(int id, UpdateGroupRequest request, CancellationToken ct = default);
    Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<GroupMemberDto>> AddMemberAsync(int id, AddGroupMemberRequest request, CancellationToken ct = default);
    Task<ServiceResult> RemoveMemberAsync(int id, int pupilId, CancellationToken ct = default);
}
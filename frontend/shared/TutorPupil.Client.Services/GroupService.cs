using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class GroupService : ApiClient, IGroupService
{
    public GroupService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<GroupDto>>> GetMineAsync(bool includeArchived = false, CancellationToken ct = default)
    {
        var query = includeArchived ? "?includeArchived=true" : string.Empty;
        return GetAsync<List<GroupDto>>($"api/groups{query}", ct);
    }

    public Task<ServiceResult<GroupDetailDto>> GetByIdAsync(int id, CancellationToken ct = default) =>
        GetAsync<GroupDetailDto>($"api/groups/{id}", ct);

    public Task<ServiceResult<GroupDto>> CreateAsync(CreateGroupRequest request, CancellationToken ct = default) =>
        PostAsync<GroupDto>("api/groups", request, ct);

    public Task<ServiceResult<GroupDto>> UpdateAsync(int id, UpdateGroupRequest request, CancellationToken ct = default) =>
        PutAsync<GroupDto>($"api/groups/{id}", request, ct);

    public Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/groups/{id}/archive", ct);

    public Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/groups/{id}/unarchive", ct);

    public Task<ServiceResult<GroupMemberDto>> AddMemberAsync(int id, AddGroupMemberRequest request, CancellationToken ct = default) =>
        PostAsync<GroupMemberDto>($"api/groups/{id}/members", request, ct);

    public Task<ServiceResult> RemoveMemberAsync(int id, int pupilId, CancellationToken ct = default) =>
        DeleteAsync($"api/groups/{id}/members/{pupilId}", ct);
}
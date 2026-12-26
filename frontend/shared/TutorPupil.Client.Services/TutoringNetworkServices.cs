using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface ITutorProfileService
{
    Task<ServiceResult<TutorProfileDto>> GetProfileAsync(CancellationToken ct = default);
    Task<ServiceResult<TutorProfileDto>> UpdateProfileAsync(UpdateTutorProfileRequest request, CancellationToken ct = default);
    Task<ServiceResult<TutorProfileDto>> SetAvailabilityAsync(bool isAvailable, CancellationToken ct = default);
    Task<ServiceResult<List<LevelDto>>> GetLevelsAsync(CancellationToken ct = default);
}

public interface ITutorCatalogService
{
    Task<ServiceResult<List<TutorCardDto>>> GetCatalogAsync(CancellationToken ct = default);
    Task<ServiceResult<TutorCardDto>> GetTutorAsync(int tutorId, CancellationToken ct = default);
}

public interface ITutorInviteService
{
    Task<ServiceResult<List<TutorInviteDto>>> GetMineAsync(CancellationToken ct = default);
    Task<ServiceResult<TutorInviteDto>> CreateAsync(CreateTutorInviteRequest request, CancellationToken ct = default);
    Task<ServiceResult> RevokeAsync(int inviteId, CancellationToken ct = default);
    Task<ServiceResult<TutorCardDto>> ResolveTokenAsync(string token, CancellationToken ct = default);
    Task<ServiceResult<TutorCardDto>> ResolveCodeAsync(string code, CancellationToken ct = default);
}

public interface IStudentRequestService
{
    Task<ServiceResult<List<ActiveTutorDto>>> GetMyTutorsAsync(CancellationToken ct = default);
    Task<ServiceResult<List<ActiveStudentDto>>> GetMyStudentsAsync(CancellationToken ct = default);
    Task<ServiceResult<List<StudentRequestDto>>> GetPupilRequestsAsync(CancellationToken ct = default);
    Task<ServiceResult<List<StudentRequestDto>>> GetTutorRequestsAsync(CancellationToken ct = default);
    Task<ServiceResult<StudentRequestDto>> CreateAsync(CreateStudentRequestRequest request, CancellationToken ct = default);
    Task<ServiceResult<StudentRequestDto>> AcceptAsync(int requestId, CancellationToken ct = default);
    Task<ServiceResult<StudentRequestDto>> DeclineAsync(int requestId, CancellationToken ct = default);
    Task<ServiceResult<StudentRequestDto>> GetByConversationAsync(int conversationId, CancellationToken ct = default);
    Task<ServiceResult> EndTutoringAsync(int tutorId, EndTutoringRequest request, CancellationToken ct = default);
}

public interface ITutorAssignmentService
{
    Task<ServiceResult<AssignmentDto>> CreateIndividualAsync(
        CreateIndividualAssignmentRequest request, CancellationToken ct = default);
}

public interface IPasswordResetAdminService
{
    Task<ServiceResult<List<PasswordResetJournalDto>>> GetJournalAsync(
        int page = 1, int pageSize = 50, CancellationToken ct = default);
}

public class TutorProfileService : ApiClient, ITutorProfileService
{
    public TutorProfileService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<TutorProfileDto>> GetProfileAsync(CancellationToken ct = default) =>
        GetAsync<TutorProfileDto>("api/tutor-profile", ct);

    public Task<ServiceResult<TutorProfileDto>> UpdateProfileAsync(UpdateTutorProfileRequest request, CancellationToken ct = default) =>
        PutAsync<TutorProfileDto>("api/tutor-profile", request, ct);

    public Task<ServiceResult<TutorProfileDto>> SetAvailabilityAsync(bool isAvailable, CancellationToken ct = default) =>
        PutAsync<TutorProfileDto>("api/tutor-profile/availability", new UpdateTutorAvailabilityRequest { IsAvailable = isAvailable }, ct);

    public Task<ServiceResult<List<LevelDto>>> GetLevelsAsync(CancellationToken ct = default) =>
        GetAsync<List<LevelDto>>("api/levels", ct);
}

public class TutorCatalogService : ApiClient, ITutorCatalogService
{
    public TutorCatalogService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<TutorCardDto>>> GetCatalogAsync(CancellationToken ct = default) =>
        GetAsync<List<TutorCardDto>>("api/tutor-catalog", ct);

    public Task<ServiceResult<TutorCardDto>> GetTutorAsync(int tutorId, CancellationToken ct = default) =>
        GetAsync<TutorCardDto>($"api/tutor-catalog/{tutorId}", ct);
}

public class TutorInviteService : ApiClient, ITutorInviteService
{
    public TutorInviteService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<TutorInviteDto>>> GetMineAsync(CancellationToken ct = default) =>
        GetAsync<List<TutorInviteDto>>("api/tutor-invites", ct);

    public Task<ServiceResult<TutorInviteDto>> CreateAsync(CreateTutorInviteRequest request, CancellationToken ct = default) =>
        PostAsync<TutorInviteDto>("api/tutor-invites", request, ct);

    public Task<ServiceResult> RevokeAsync(int inviteId, CancellationToken ct = default) =>
        PostNoContentAsync($"api/tutor-invites/{inviteId}/revoke", ct);

    public Task<ServiceResult<TutorCardDto>> ResolveTokenAsync(string token, CancellationToken ct = default) =>
        GetAsync<TutorCardDto>($"api/invites/{token}", ct);

    public Task<ServiceResult<TutorCardDto>> ResolveCodeAsync(string code, CancellationToken ct = default) =>
        PostAsync<TutorCardDto>("api/invites/resolve-code", new ResolveInviteCodeRequest { Code = code }, ct);
}

public class StudentRequestService : ApiClient, IStudentRequestService
{
    public StudentRequestService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<ActiveTutorDto>>> GetMyTutorsAsync(CancellationToken ct = default) =>
        GetAsync<List<ActiveTutorDto>>("api/pupil/tutors", ct);

    public Task<ServiceResult<List<ActiveStudentDto>>> GetMyStudentsAsync(CancellationToken ct = default) =>
        GetAsync<List<ActiveStudentDto>>("api/tutor/students", ct);

    public Task<ServiceResult<List<StudentRequestDto>>> GetPupilRequestsAsync(CancellationToken ct = default) =>
        GetAsync<List<StudentRequestDto>>("api/student-requests", ct);

    public Task<ServiceResult<List<StudentRequestDto>>> GetTutorRequestsAsync(CancellationToken ct = default) =>
        GetAsync<List<StudentRequestDto>>("api/tutor/student-requests", ct);

    public Task<ServiceResult<StudentRequestDto>> CreateAsync(CreateStudentRequestRequest request, CancellationToken ct = default) =>
        PostAsync<StudentRequestDto>("api/student-requests", request, ct);

    public Task<ServiceResult<StudentRequestDto>> AcceptAsync(int requestId, CancellationToken ct = default) =>
        PostAsync<StudentRequestDto>($"api/student-requests/{requestId}/accept", null, ct);

    public Task<ServiceResult<StudentRequestDto>> DeclineAsync(int requestId, CancellationToken ct = default) =>
        PostAsync<StudentRequestDto>($"api/student-requests/{requestId}/decline", null, ct);

    public Task<ServiceResult<StudentRequestDto>> GetByConversationAsync(int conversationId, CancellationToken ct = default) =>
        GetAsync<StudentRequestDto>($"api/student-requests/by-conversation/{conversationId}", ct);

    public Task<ServiceResult> EndTutoringAsync(int tutorId, EndTutoringRequest request, CancellationToken ct = default) =>
        PostNoContentAsync($"api/pupil/tutors/{tutorId}/end", request, ct);
}

public class TutorAssignmentService : ApiClient, ITutorAssignmentService
{
    public TutorAssignmentService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<AssignmentDto>> CreateIndividualAsync(
        CreateIndividualAssignmentRequest request, CancellationToken ct = default) =>
        PostAsync<AssignmentDto>("api/tutor/assignments/individual", request, ct);
}

public class PasswordResetAdminService : ApiClient, IPasswordResetAdminService
{
    public PasswordResetAdminService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<PasswordResetJournalDto>>> GetJournalAsync(
        int page = 1, int pageSize = 50, CancellationToken ct = default) =>
        GetAsync<List<PasswordResetJournalDto>>(
            $"api/admin/password-reset-requests?page={page}&pageSize={pageSize}", ct);
}

using Microsoft.AspNetCore.Identity;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services;

public interface IAccountService
{
    Task<IdentityResult> RegisterAsync(string email, string password, string fullName, string role);
}

public interface IUserProfileService
{
    Task<ServiceResult> CreateProfileForUserAsync(int userId, string role, string fullName, string email);
    Task<ServiceResult<CurrentUserDto>> GetCurrentAsync(int userId);
    Task<ServiceResult<CurrentUserDto>> UpdateLanguageAsync(int userId, string language);
}

public interface ITutorProfileService
{
    Task<ServiceResult<TutorProfileDto>> GetAsync(int userId);
    Task<ServiceResult<TutorProfileDto>> UpdateAsync(int userId, UpdateTutorProfileRequest request);
    Task<ServiceResult<TutorProfileDto>> SetAvailabilityAsync(int userId, bool isAvailable);
    Task<ServiceResult<List<TutorCardDto>>> GetCatalogAsync();
    Task<ServiceResult<TutorCardDto>> GetCatalogItemAsync(int tutorId);
}

public interface ITutorInviteService
{
    Task<ServiceResult<List<TutorInviteDto>>> GetMineAsync(int userId);
    Task<ServiceResult<TutorInviteDto>> CreateAsync(int userId, CreateTutorInviteRequest request);
    Task<ServiceResult> RevokeAsync(int userId, int inviteId);
    Task<ServiceResult<TutorCardDto>> ResolveTokenAsync(int userId, string token);
    Task<ServiceResult<TutorCardDto>> ResolveCodeAsync(int userId, string code);
}

public interface IStudentRequestService
{
    Task<ServiceResult<List<ActiveTutorDto>>> GetMyTutorsAsync(int userId);
    Task<ServiceResult<List<ActiveStudentDto>>> GetMyStudentsAsync(int userId);
    Task<ServiceResult<List<StudentRequestDto>>> GetPupilRequestsAsync(int userId);
    Task<ServiceResult<List<StudentRequestDto>>> GetTutorRequestsAsync(int userId);
    Task<ServiceResult<StudentRequestDto>> CreateAsync(int userId, CreateStudentRequestRequest request);
    Task<ServiceResult<StudentRequestDto>> AcceptAsync(int userId, int requestId);
    Task<ServiceResult<StudentRequestDto>> DeclineAsync(int userId, int requestId);
    Task<ServiceResult<StudentRequestDto>> GetByConversationAsync(int userId, int conversationId);
    Task<ServiceResult> EndTutoringAsync(int userId, int tutorId, string reason);
}

public interface IPasswordResetService
{
    Task<ForgotPasswordResponse> ForgotAsync(string email, bool isDevelopment);
    Task<ServiceResult> ResetAsync(ResetPasswordRequest request);
    Task<List<PasswordResetJournalDto>> GetJournalAsync(int page = 1, int pageSize = 50);
}

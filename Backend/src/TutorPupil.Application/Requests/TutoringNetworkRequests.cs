namespace TutorPupil.Application.Requests;

public record UpdateTutorProfileRequest(string Name, string? Bio, List<string>? Levels);

public record UpdateTutorAvailabilityRequest(bool IsAvailable);

public record CreateTutorInviteRequest(string Type);

public record ResolveInviteCodeRequest(string Code);

public record CreateStudentRequestRequest(
    int TutorId,
    string Goal,
    string LevelCode,
    string? InviteToken = null,
    string? InviteCode = null);

public record EndTutoringRequest(string Reason);

public record CreateIndividualAssignmentRequest(int PupilId, int ExerciseId, DateTime? DueAt = null);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Token, string NewPassword);

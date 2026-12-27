namespace TutorPupil.Application.DTO;

public record CurrentUserDto(
    int Id,
    string Email,
    string FullName,
    string Role,
    int? TutorId,
    int? PupilId,
    string? PreferredUiLanguage);

public record TutorProfileDto(
    int Id,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels,
    bool IsAvailable);

public record TutorCardDto(
    int Id,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels);

public record TutorInviteDto(
    int Id,
    string Type,
    string Token,
    string Code,
    bool IsRevoked,
    DateTime CreatedAt,
    DateTime? RevokedAt,
    DateTime? UsedAt);

public record ActiveTutorDto(
    int TutorId,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels,
    int ConversationId);

public record ActiveStudentDto(
    int PupilId,
    string Name,
    DateTime StartedAt,
    int ConversationId);

public record StudentRequestDto(
    int Id,
    int TutorId,
    int PupilId,
    string TutorName,
    string PupilName,
    string Goal,
    string LevelCode,
    string Status,
    int ConversationId,
    DateTime CreatedAt,
    DateTime? RespondedAt);

public record ForgotPasswordResponse(string Message, string? DevResetLink);

public record PasswordResetJournalDto(
    int Id,
    string Email,
    DateTime RequestedAt,
    DateTime? ExpiresAt,
    string DeliveryStatus,
    DateTime? CompletedAt,
    string? FailureCode);

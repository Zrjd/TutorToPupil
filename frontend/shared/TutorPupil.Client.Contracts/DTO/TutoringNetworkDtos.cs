namespace TutorPupil.Client.Contracts.DTO;

public sealed record CurrentUserDto(
    int Id,
    string Email,
    string FullName,
    string Role,
    int? TutorId,
    int? PupilId,
    string? PreferredUiLanguage);

public sealed record LevelDto(string Code, string Label);

public sealed record TutorProfileDto(
    int Id,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels,
    bool IsAvailable);

public sealed record TutorCardDto(
    int Id,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels);

public sealed record TutorInviteDto(
    int Id,
    string Type,
    string Token,
    string Code,
    bool IsRevoked,
    DateTime CreatedAt,
    DateTime? RevokedAt,
    DateTime? UsedAt);

public sealed record ActiveTutorDto(
    int TutorId,
    string Name,
    string Bio,
    IReadOnlyList<string> Levels,
    int ConversationId)
{
    /// <summary>Уровни одной строкой для отображения в карточке.</summary>
    public string LevelsText => string.Join(", ", Levels);
}

public sealed record ActiveStudentDto(
    int PupilId,
    string Name,
    DateTime StartedAt,
    int ConversationId);

public sealed record StudentRequestDto(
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

public sealed record ForgotPasswordResponse(string Message);

public sealed record PasswordResetJournalDto(
    int Id,
    string Email,
    DateTime RequestedAt,
    DateTime? ExpiresAt,
    string DeliveryStatus,
    DateTime? CompletedAt,
    string? FailureCode);

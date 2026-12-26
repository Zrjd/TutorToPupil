namespace TutorPupil.Infrastructure.Entities;

public class PasswordResetRequestEntity
{
    public int Id { get; set; }
    public int? UserId { get; set; }

    /// <summary>Normalized email.</summary>
    public string Email { get; set; } = string.Empty;

    public DateTime RequestedAt { get; set; }
    public DateTime? ExpiresAt { get; set; }

    /// <summary>Sent, Failed or UnknownEmail.</summary>
    public string DeliveryStatus { get; set; } = string.Empty;

    public DateTime? CompletedAt { get; set; }
    public string? FailureCode { get; set; }

    public UserEntity? User { get; set; }
}

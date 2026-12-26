namespace TutorPupil.Infrastructure.Entities;

public class TutorInviteEntity
{
    public int Id { get; set; }
    public int TutorId { get; set; }

    /// <summary>Shared or Personal.</summary>
    public string Type { get; set; } = string.Empty;

    public string Token { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public int? UsedByPupilId { get; set; }

    public TutorEntity Tutor { get; set; } = null!;
    public PupilEntity? UsedByPupil { get; set; }
}

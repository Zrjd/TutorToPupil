using Microsoft.AspNetCore.Identity;

namespace TutorPupil.Infrastructure.Entities;

public class UserEntity : IdentityUser<int>
{
    // IdentityUser уже содержит: Id, UserName, Email, PasswordHash, etc.
    // Можешь добавить свои поля:
    public string? FullName { get; set; }
    public string Role { get; set; } = "Pupil"; // "Tutor" или "Pupil"
    public string? PreferredUiLanguage { get; set; }
}
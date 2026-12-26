namespace TutorPupil.Application.Requests;

/// <summary>Роли, которые пользователь может выбрать при самостоятельной регистрации.</summary>
public static class AuthRoles
{
    public const string Tutor = "Tutor";
    public const string Pupil = "Pupil";
    public const string Admin = "Admin";

    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        Tutor,
        Pupil
    };

    /// <summary>Проверка роли без учёта регистра.</summary>
    public static bool IsAllowed(string? role) => !string.IsNullOrWhiteSpace(role) && Allowed.Contains(role.Trim());

    /// <summary>Приводит роль к каноническому виду: <c>Tutor</c> или <c>Pupil</c>.</summary>
    public static string Normalize(string role)
    {
        var trimmed = role.Trim();
        return char.ToUpperInvariant(trimmed[0]) + trimmed[1..].ToLowerInvariant();
    }
}

/// <summary>Данные для регистрации пользователя.</summary>
/// <param name="Email">Электронная почта.</param>
/// <param name="Password">Пароль.</param>
/// <param name="FullName">Полное имя.</param>
/// <param name="Role">Роль: Tutor или Pupil.</param>
public record RegisterRequest(string Email, string Password, string FullName, string Role);

/// <summary>Данные для входа.</summary>
/// <param name="Email">Электронная почта.</param>
/// <param name="Password">Пароль.</param>
public record LoginRequest(string Email, string Password);

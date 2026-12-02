namespace TutorPupil.Client.Contracts;

/// <summary>Ответ на успешную регистрацию.</summary>
public sealed record RegisterResponse(string Message);

/// <summary>Ответ на успешный вход.</summary>
/// <param name="Token">JWT-токен доступа.</param>
public sealed record LoginResponse(string Token);

/// <summary>Данные для регистрации пользователя.</summary>
/// <param name="Email">Электронная почта.</param>
/// <param name="Password">Пароль.</param>
/// <param name="FullName">Полное имя.</param>
/// <param name="Role">Роль: Tutor или Pupil.</param>
public sealed record RegisterRequest
{
    /// <summary>Электронная почта.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Пароль.</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>Полное имя.</summary>
    public string FullName { get; set; } = string.Empty;

    /// <summary>Роль: Tutor или Pupil.</summary>
    public string Role { get; set; } = string.Empty;
}

/// <summary>Данные для входа.</summary>
/// <param name="Email">Электронная почта.</param>
/// <param name="Password">Пароль.</param>
public sealed record LoginRequest
{
    /// <summary>Электронная почта.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Пароль.</summary>
    public string Password { get; set; } = string.Empty;
}
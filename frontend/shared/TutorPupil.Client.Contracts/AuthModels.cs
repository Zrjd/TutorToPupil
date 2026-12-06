using System.ComponentModel.DataAnnotations;

namespace TutorPupil.Client.Contracts;

/// <summary>Ответ на успешную регистрацию.</summary>
public sealed record RegisterResponse(string Message);

/// <summary>Ответ на успешный вход.</summary>
/// <param name="Token">JWT-токен доступа.</param>
public sealed record LoginResponse(string Token);

/// <summary>Данные для регистрации пользователя.</summary>
public sealed class RegisterRequest
{
    /// <summary>Электронная почта.</summary>
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Пароль.</summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    [MinLength(6, ErrorMessage = "Пароль должен быть не короче 6 символов.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Полное имя.</summary>
    [Required(ErrorMessage = "Укажите полное имя.")]
    [MaxLength(200, ErrorMessage = "Имя не может быть длиннее 200 символов.")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Роль: Tutor или Pupil.</summary>
    [Required(ErrorMessage = "Выберите роль.")]
    public string Role { get; set; } = string.Empty;
}

/// <summary>Данные для входа.</summary>
public sealed class LoginRequest
{
    /// <summary>Электронная почта.</summary>
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Пароль.</summary>
    [Required(ErrorMessage = "Укажите пароль.")]
    public string Password { get; set; } = string.Empty;
}

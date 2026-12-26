using System.ComponentModel.DataAnnotations;

namespace TutorPupil.Client.Contracts.Requests;

public sealed class UpdateTutorProfileRequest
{
    [Required(ErrorMessage = "Укажите имя.")]
    [MaxLength(200, ErrorMessage = "Имя не может быть длиннее 200 символов.")]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000, ErrorMessage = "Описание не может быть длиннее 1000 символов.")]
    public string? Bio { get; set; }

    public List<string> Levels { get; set; } = new();
}

public sealed class UpdateTutorAvailabilityRequest
{
    public bool IsAvailable { get; set; }
}

public sealed class CreateTutorInviteRequest
{
    public string Type { get; set; } = "Shared";
}

public sealed class ResolveInviteCodeRequest
{
    [Required(ErrorMessage = "Введите код приглашения.")]
    public string Code { get; set; } = string.Empty;
}

public sealed class CreateStudentRequestRequest
{
    public int TutorId { get; set; }

    [Required(ErrorMessage = "Опишите цель обучения.")]
    [MaxLength(1000, ErrorMessage = "Цель не может быть длиннее 1000 символов.")]
    public string Goal { get; set; } = string.Empty;

    [Required(ErrorMessage = "Выберите уровень.")]
    public string LevelCode { get; set; } = string.Empty;

    public string? InviteToken { get; set; }
    public string? InviteCode { get; set; }
}

public sealed class EndTutoringRequest
{
    [Required(ErrorMessage = "Укажите причину.")]
    [MaxLength(1000, ErrorMessage = "Причина не может быть длиннее 1000 символов.")]
    public string Reason { get; set; } = string.Empty;
}

public sealed class ForgotPasswordRequest
{
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    public string Email { get; set; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required(ErrorMessage = "Укажите email.")]
    [EmailAddress(ErrorMessage = "Некорректный email.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Токен обязателен.")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "Укажите новый пароль.")]
    [MinLength(6, ErrorMessage = "Пароль должен быть не короче 6 символов.")]
    public string NewPassword { get; set; } = string.Empty;
}

public sealed class CreateIndividualAssignmentRequest
{
    public int PupilId { get; set; }
    public int ExerciseId { get; set; }
    public DateTime? DueAt { get; set; }
}

namespace TutorPupil.Application.DTO
{
    /// <summary>Учётная запись пользователя.</summary>
    /// <param name="Id">Идентификатор учётной записи.</param>
    /// <param name="UserName">Имя пользователя для входа.</param>
    /// <param name="Email">Электронная почта.</param>
    /// <param name="FullName">Полное имя.</param>
    /// <param name="Role">Роль: Tutor или Pupil.</param>
    public record UserDto(
        int Id,
        string? UserName,
        string? Email,
        string? FullName,
        string Role
    );
}

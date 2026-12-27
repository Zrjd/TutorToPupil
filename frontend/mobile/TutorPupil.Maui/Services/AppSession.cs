namespace TutorPupil.Maui.Services;

/// <summary>Роль и идентификатор текущего пользователя для интерфейса MAUI.</summary>
public static class AppSession
{
    public static string? Role { get; set; }
    public static int UserId { get; set; }

    public static bool IsRole(string role) =>
        string.Equals(Role, role, StringComparison.OrdinalIgnoreCase);

    public static void Clear()
    {
        Role = null;
        UserId = 0;
    }
}

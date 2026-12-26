namespace TutorPupil.Infrastructure.Configuration;

public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "TutorPupil";
    public bool EnableSsl { get; set; } = true;
}

public sealed class PasswordResetOptions
{
    public const string SectionName = "PasswordReset";

    public string WebPublicUrl { get; set; } = "http://localhost:5123";
    public int TokenLifetimeMinutes { get; set; } = 60;
}

public sealed class AdminSeedOptions
{
    public const string SectionName = "Admin";

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = "Администратор";
}

namespace TutorPupil.Application.Services;

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string link, CancellationToken cancellationToken = default);
}

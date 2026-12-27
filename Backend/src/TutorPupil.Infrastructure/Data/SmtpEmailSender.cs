using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPupil.Application.Resources;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Configuration;

namespace TutorPupil.Infrastructure.Data;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly IOptions<SmtpOptions> _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(IOptions<SmtpOptions> options, ILogger<SmtpEmailSender> logger)
    {
        _options = options;
        _logger = logger;
    }

    public async Task SendPasswordResetAsync(
        string email, string link, CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.Host) ||
            string.IsNullOrWhiteSpace(options.FromEmail))
        {
            throw new InvalidOperationException("SMTP не настроен.");
        }

        var bodyTemplate = ApiText.Get(
            "Для смены пароля перейдите по ссылке:\n{link}\n\nСсылка действует 1 час.");
        using var message = new MailMessage
        {
            From = new MailAddress(options.FromEmail, options.FromName),
            Subject = ApiText.Get("Восстановление пароля TutorPupil"),
            Body = bodyTemplate.Replace("{link}", link),
            IsBodyHtml = false
        };
        message.To.Add(email);

        using var client = new SmtpClient(options.Host, options.Port)
        {
            EnableSsl = options.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false
        };
        if (!string.IsNullOrWhiteSpace(options.UserName))
        {
            client.Credentials = new NetworkCredential(options.UserName, options.Password);
        }

        await client.SendMailAsync(message, cancellationToken);
        _logger.LogInformation("Письмо восстановления пароля отправлено.");
    }
}

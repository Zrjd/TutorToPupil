using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Configuration;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class PasswordResetRepository : IPasswordResetService
{
    private const string GenericMessage =
        "Если аккаунт с таким email существует, письмо со ссылкой отправлено.";
    private const string InvalidLinkMessage = "Ссылка недействительна или истекла.";

    private readonly AppDbContext _db;
    private readonly UserManager<UserEntity> _users;
    private readonly IEmailSender _emailSender;
    private readonly IOptions<PasswordResetOptions> _options;
    private readonly PasswordResetThrottle _throttle;
    private readonly ILogger<PasswordResetRepository> _logger;

    public PasswordResetRepository(
        AppDbContext db,
        UserManager<UserEntity> users,
        IEmailSender emailSender,
        IOptions<PasswordResetOptions> options,
        PasswordResetThrottle throttle,
        ILogger<PasswordResetRepository> logger)
    {
        _db = db;
        _users = users;
        _emailSender = emailSender;
        _options = options;
        _throttle = throttle;
        _logger = logger;
    }

    public async Task<ForgotPasswordResponse> ForgotAsync(string email, bool isDevelopment)
    {
        var trimmed = email.Trim();
        var response = new ForgotPasswordResponse(ApiText.Get(GenericMessage), null);
        var now = DateTime.UtcNow;
        if (!_throttle.TryAcquire(trimmed, now))
        {
            return response;
        }

        var user = await _users.FindByEmailAsync(trimmed);
        if (user is null)
        {
            _db.PasswordResetRequests.Add(new PasswordResetRequestEntity
            {
                Email = trimmed.ToLowerInvariant(),
                RequestedAt = now,
                DeliveryStatus = "UnknownEmail"
            });
            await _db.SaveChangesAsync();
            return response;
        }

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var link = BuildLink(trimmed.ToLowerInvariant(), token);
        var expiresAt = now.AddMinutes(Math.Max(1, _options.Value.TokenLifetimeMinutes));
        var entry = new PasswordResetRequestEntity
        {
            UserId = user.Id,
            Email = trimmed.ToLowerInvariant(),
            RequestedAt = now,
            ExpiresAt = expiresAt,
            DeliveryStatus = "Sent"
        };

        if (!isDevelopment)
        {
            try
            {
                await _emailSender.SendPasswordResetAsync(trimmed, link);
            }
            catch (Exception ex)
            {
                entry.DeliveryStatus = "Failed";
                entry.FailureCode = ex.GetType().Name;
                _db.PasswordResetRequests.Add(entry);
                await _db.SaveChangesAsync();
                _logger.LogWarning("Не удалось отправить письмо восстановления пароля: {ErrorType}", ex.GetType().Name);
                return response;
            }
        }

        _db.PasswordResetRequests.Add(entry);
        await _db.SaveChangesAsync();
        return isDevelopment
            ? new ForgotPasswordResponse(ApiText.Get(GenericMessage), link)
            : response;
    }

    public async Task<ServiceResult> ResetAsync(ResetPasswordRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            return ServiceResult.Conflict(InvalidLinkMessage);
        }

        var result = await _users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            return ServiceResult.Conflict(InvalidLinkMessage);
        }

        var entry = await _db.PasswordResetRequests
            .Where(r => r.UserId == user.Id && r.CompletedAt == null)
            .OrderByDescending(r => r.RequestedAt)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync();
        if (entry is not null)
        {
            entry.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return ServiceResult.Ok();
    }

    public async Task<List<PasswordResetJournalDto>> GetJournalAsync(int page = 1, int pageSize = 50)
    {
        var safePage = Math.Max(1, page);
        var safeSize = Math.Clamp(pageSize, 1, 200);
        return await _db.PasswordResetRequests
            .AsNoTracking()
            .OrderByDescending(r => r.RequestedAt)
            .ThenByDescending(r => r.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(r => new PasswordResetJournalDto(
                r.Id,
                r.Email,
                r.RequestedAt,
                r.ExpiresAt,
                r.DeliveryStatus,
                r.CompletedAt,
                r.FailureCode))
            .ToListAsync();
    }

    private string BuildLink(string email, string token)
    {
        var baseUrl = _options.Value.WebPublicUrl.TrimEnd('/');
        return $"{baseUrl}/reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }
}

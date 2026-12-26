using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPupil.Application.Requests;
using TutorPupil.Infrastructure.Configuration;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public sealed class AdminSeeder
{
    private readonly UserManager<UserEntity> _users;
    private readonly IOptions<AdminSeedOptions> _options;
    private readonly ILogger<AdminSeeder> _logger;

    public AdminSeeder(
        UserManager<UserEntity> users,
        IOptions<AdminSeedOptions> options,
        ILogger<AdminSeeder> logger)
    {
        _users = users;
        _options = options;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        var options = _options.Value;
        if (string.IsNullOrWhiteSpace(options.Email))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(options.Password))
        {
            throw new InvalidOperationException("Не задан пароль администратора.");
        }

        var existing = await _users.FindByEmailAsync(options.Email.Trim());
        if (existing is not null)
        {
            if (existing.Role != AuthRoles.Admin)
            {
                throw new InvalidOperationException(
                    "Email администратора уже занят пользователем с другой ролью.");
            }

            return;
        }

        var user = new UserEntity
        {
            UserName = options.Email.Trim(),
            Email = options.Email.Trim(),
            FullName = options.FullName,
            Role = AuthRoles.Admin
        };

        var result = await _users.CreateAsync(user, options.Password);
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(e => e.Code));
            throw new InvalidOperationException($"Не удалось создать администратора: {codes}");
        }

        _logger.LogInformation("Создан администратор из параметров запуска.");
    }
}

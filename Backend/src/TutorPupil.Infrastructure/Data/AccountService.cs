using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class AccountService : IAccountService
{
    private readonly AppDbContext _db;
    private readonly UserManager<UserEntity> _users;
    private readonly IUserProfileService _profiles;

    public AccountService(
        AppDbContext db,
        UserManager<UserEntity> users,
        IUserProfileService profiles)
    {
        _db = db;
        _users = users;
        _profiles = profiles;
    }

    public async Task<IdentityResult> RegisterAsync(
        string email, string password, string fullName, string role)
    {
        var normalizedRole = AuthRoles.Normalize(role);
        if (normalizedRole != AuthRoles.Tutor && normalizedRole != AuthRoles.Pupil)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = nameof(IdentityErrorDescriber.InvalidRoleName),
                Description = "Роль недоступна для регистрации."
            });
        }

        var useTransaction = _db.Database.IsRelational();
        await using var transaction = useTransaction
            ? await _db.Database.BeginTransactionAsync()
            : null;

        var user = new UserEntity
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            Role = normalizedRole,
            PreferredUiLanguage = TutorPupil.Application.Resources.UiLanguages.FromCultureName(CultureInfo.CurrentUICulture.Name)
        };

        var result = await _users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }

            return result;
        }

        var profileResult = await _profiles.CreateProfileForUserAsync(
            user.Id, normalizedRole, fullName, email);
        if (!profileResult.IsSuccess)
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }
            else
            {
                await _users.DeleteAsync(user);
            }

            return IdentityResult.Failed(new IdentityError
            {
                Code = "ProfileCreationFailed",
                Description = profileResult.Detail ?? "Не удалось создать профиль."
            });
        }

        if (transaction is not null)
        {
            await transaction.CommitAsync();
        }

        return IdentityResult.Success;
    }
}

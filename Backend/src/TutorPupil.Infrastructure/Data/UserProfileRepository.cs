using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class UserProfileRepository : IUserProfileService
{
    private readonly AppDbContext _db;

    public UserProfileRepository(AppDbContext db) => _db = db;

    public async Task<ServiceResult> CreateProfileForUserAsync(
        int userId, string role, string fullName, string email)
    {
        if (role == AuthRoles.Tutor)
        {
            _db.Tutors.Add(new TutorEntity
            {
                Name = fullName.Trim(),
                UserId = userId,
                Subject = string.Empty,
                HourlyRate = 0,
                Bio = string.Empty,
                IsAvailable = false
            });
        }
        else if (role == AuthRoles.Pupil)
        {
            _db.Pupils.Add(new PupilEntity
            {
                Name = fullName.Trim(),
                UserId = userId,
                Grade = 0,
                ContactInfo = email
            });
        }
        else
        {
            return ServiceResult.Forbidden("Для этой роли профиль не создаётся.");
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<CurrentUserDto>> GetCurrentAsync(int userId)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return ServiceResult<CurrentUserDto>.NotFound("Пользователь не найден.");
        }

        var tutorId = await _db.Tutors
            .Where(t => t.UserId == userId)
            .Select(t => (int?)t.Id)
            .FirstOrDefaultAsync();
        var pupilId = await _db.Pupils
            .Where(p => p.UserId == userId)
            .Select(p => (int?)p.Id)
            .FirstOrDefaultAsync();

        return ServiceResult<CurrentUserDto>.Ok(new CurrentUserDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName ?? user.UserName ?? string.Empty,
            user.Role,
            tutorId,
            pupilId,
            user.PreferredUiLanguage));
    }

    public async Task<ServiceResult<CurrentUserDto>> UpdateLanguageAsync(int userId, string language)
    {
        var desired = UiLanguages.Normalize(language);
        if (desired is null)
        {
            return ServiceResult<CurrentUserDto>.BadRequest("Язык интерфейса не поддерживается.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null)
        {
            return ServiceResult<CurrentUserDto>.NotFound("Пользователь не найден.");
        }

        user.PreferredUiLanguage = desired;
        await _db.SaveChangesAsync();
        return await GetCurrentAsync(userId);
    }
}

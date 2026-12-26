using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class TutorInviteRepository : ITutorInviteService
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private readonly AppDbContext _db;

    public TutorInviteRepository(AppDbContext db) => _db = db;

    public async Task<ServiceResult<List<TutorInviteDto>>> GetMineAsync(int userId)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult<List<TutorInviteDto>>.Forbidden(
                "Учётная запись не привязана к преподавателю.");
        }

        var invites = await _db.TutorInvites
            .AsNoTracking()
            .Where(i => i.TutorId == tutorId.Value)
            .OrderByDescending(i => i.CreatedAt)
            .ThenByDescending(i => i.Id)
            .ToListAsync();
        return ServiceResult<List<TutorInviteDto>>.Ok(invites.Select(Map).ToList());
    }

    public async Task<ServiceResult<TutorInviteDto>> CreateAsync(
        int userId, CreateTutorInviteRequest request)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult<TutorInviteDto>.Forbidden(
                "Учётная запись не привязана к преподавателю.");
        }

        var type = request.Type.Trim().Equals("Shared", StringComparison.OrdinalIgnoreCase)
            ? "Shared"
            : "Personal";

        var invite = new TutorInviteEntity
        {
            TutorId = tutorId.Value,
            Type = type,
            Token = await GenerateUniqueTokenAsync(),
            Code = await GenerateUniqueCodeAsync(),
            CreatedAt = DateTime.UtcNow
        };
        _db.TutorInvites.Add(invite);
        await _db.SaveChangesAsync();
        return ServiceResult<TutorInviteDto>.Ok(Map(invite));
    }

    public async Task<ServiceResult> RevokeAsync(int userId, int inviteId)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        var invite = await _db.TutorInvites
            .FirstOrDefaultAsync(i => i.Id == inviteId && i.TutorId == tutorId.Value);
        if (invite is null)
        {
            return ServiceResult.NotFound("Приглашение не найдено.");
        }

        if (!invite.IsRevoked)
        {
            invite.IsRevoked = true;
            invite.RevokedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return ServiceResult.Ok();
    }

    public async Task<ServiceResult<TutorCardDto>> ResolveTokenAsync(int userId, string token) =>
        await ResolveAsync(userId, i => i.Token == token);

    public async Task<ServiceResult<TutorCardDto>> ResolveCodeAsync(int userId, string code) =>
        await ResolveAsync(userId, i => i.Code == code.Trim().ToUpperInvariant());

    private async Task<ServiceResult<TutorCardDto>> ResolveAsync(
        int userId, System.Linq.Expressions.Expression<Func<TutorInviteEntity, bool>> predicate)
    {
        if (!await _db.Pupils.AnyAsync(p => p.UserId == userId))
        {
            return ServiceResult<TutorCardDto>.Forbidden("Действие доступно только ученику.");
        }

        var invite = await _db.TutorInvites
            .AsNoTracking()
            .Include(i => i.Tutor)
            .ThenInclude(t => t.Levels)
            .FirstOrDefaultAsync(predicate);

        if (invite is null || !IsUsable(invite))
        {
            return ServiceResult<TutorCardDto>.NotFound("Приглашение недействительно.");
        }

        return ServiceResult<TutorCardDto>.Ok(new TutorCardDto(
            invite.Tutor.Id,
            invite.Tutor.Name,
            invite.Tutor.Bio,
            invite.Tutor.Levels.Select(l => l.LevelCode)
                .OrderBy(LevelOrder)
                .ToList()));
    }

    internal static bool IsUsable(TutorInviteEntity invite) =>
        !invite.IsRevoked &&
        invite.Tutor.IsAvailable &&
        invite.Tutor.Levels.Count > 0 &&
        (invite.Type == "Shared" || invite.UsedAt is null);

    private async Task<string> GenerateUniqueTokenAsync()
    {
        while (true)
        {
            var bytes = RandomNumberGenerator.GetBytes(24);
            var token = Convert.ToBase64String(bytes)
                .Replace('+', '-')
                .Replace('/', '_')
                .TrimEnd('=');
            if (!await _db.TutorInvites.AnyAsync(i => i.Token == token))
            {
                return token;
            }
        }
    }

    private async Task<string> GenerateUniqueCodeAsync()
    {
        while (true)
        {
            var chars = new char[8];
            for (var i = 0; i < chars.Length; i++)
            {
                chars[i] = CodeAlphabet[RandomNumberGenerator.GetInt32(CodeAlphabet.Length)];
            }

            var code = new string(chars);
            if (!await _db.TutorInvites.AnyAsync(i => i.Code == code))
            {
                return code;
            }
        }
    }

    private async Task<int?> ResolveTutorIdAsync(int userId) =>
        await _db.Tutors.Where(t => t.UserId == userId).Select(t => (int?)t.Id).FirstOrDefaultAsync();

    private static TutorInviteDto Map(TutorInviteEntity invite) =>
        new(invite.Id, invite.Type, invite.Token, invite.Code, invite.IsRevoked,
            invite.CreatedAt, invite.RevokedAt, invite.UsedAt);

    private static int LevelOrder(string code) =>
        CefrLevels.All.ToList().FindIndex(x => x.Code == code);
}

using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class StudentRequestRepository : IStudentRequestService
{
    private readonly AppDbContext _db;

    public StudentRequestRepository(AppDbContext db) => _db = db;

    public async Task<ServiceResult<List<ActiveTutorDto>>> GetMyTutorsAsync(int userId)
    {
        var pupilId = await ResolvePupilIdAsync(userId);
        if (pupilId is null)
        {
            return ServiceResult<List<ActiveTutorDto>>.Forbidden("Учётная запись не привязана к ученику.");
        }

        var links = await _db.TutorStudentLinks
            .AsNoTracking()
            .Include(l => l.Tutor).ThenInclude(t => t.Levels)
            .Include(l => l.Tutor).ThenInclude(t => t.User)
            .Where(l => l.PupilId == pupilId.Value && l.IsActive)
            .OrderBy(l => l.Tutor.Name)
            .ToListAsync();

        var items = new List<ActiveTutorDto>();
        foreach (var link in links)
        {
            var conversationId = 0;
            if (link.Tutor.UserId is not null)
            {
                var conversation = await DirectConversationFactory.FindAsync(
                    _db, userId, link.Tutor.UserId.Value);
                conversationId = conversation?.Id ?? 0;
            }

            items.Add(new ActiveTutorDto(
                link.Tutor.Id,
                link.Tutor.Name,
                link.Tutor.Bio,
                link.Tutor.Levels.Select(l => l.LevelCode).OrderBy(LevelOrder).ToList(),
                conversationId));
        }

        return ServiceResult<List<ActiveTutorDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<ActiveStudentDto>>> GetMyStudentsAsync(int userId)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult<List<ActiveStudentDto>>.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        var links = await _db.TutorStudentLinks
            .AsNoTracking()
            .Include(l => l.Pupil).ThenInclude(p => p.User)
            .Where(l => l.TutorId == tutorId.Value && l.IsActive)
            .OrderBy(l => l.Pupil.Name)
            .ToListAsync();

        var items = new List<ActiveStudentDto>();
        foreach (var link in links)
        {
            var conversationId = 0;
            if (link.Pupil.UserId is not null)
            {
                var conversation = await DirectConversationFactory.FindAsync(
                    _db, userId, link.Pupil.UserId.Value);
                conversationId = conversation?.Id ?? 0;
            }

            items.Add(new ActiveStudentDto(
                link.Pupil.Id, link.Pupil.Name, link.StartedAt, conversationId));
        }

        return ServiceResult<List<ActiveStudentDto>>.Ok(items);
    }

    public async Task<ServiceResult<List<StudentRequestDto>>> GetPupilRequestsAsync(int userId)
    {
        var pupilId = await ResolvePupilIdAsync(userId);
        if (pupilId is null)
        {
            return ServiceResult<List<StudentRequestDto>>.Forbidden("Учётная запись не привязана к ученику.");
        }

        var requests = await _db.TutorStudentRequests
            .AsNoTracking()
            .Include(r => r.Tutor)
            .Include(r => r.Pupil)
            .Where(r => r.PupilId == pupilId.Value)
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync();
        return ServiceResult<List<StudentRequestDto>>.Ok(requests.Select(Map).ToList());
    }

    public async Task<ServiceResult<List<StudentRequestDto>>> GetTutorRequestsAsync(int userId)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult<List<StudentRequestDto>>.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        var requests = await _db.TutorStudentRequests
            .AsNoTracking()
            .Include(r => r.Tutor)
            .Include(r => r.Pupil)
            .Where(r => r.TutorId == tutorId.Value &&
                        (r.Status == "Pending" || r.Status == "Declined"))
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .ToListAsync();
        return ServiceResult<List<StudentRequestDto>>.Ok(requests.Select(Map).ToList());
    }

    public async Task<ServiceResult<StudentRequestDto>> CreateAsync(
        int userId, CreateStudentRequestRequest request)
    {
        var pupil = await _db.Pupils.FirstOrDefaultAsync(p => p.UserId == userId);
        if (pupil is null)
        {
            return ServiceResult<StudentRequestDto>.Forbidden("Учётная запись не привязана к ученику.");
        }

        var tutor = await _db.Tutors
            .Include(t => t.Levels)
            .FirstOrDefaultAsync(t => t.Id == request.TutorId);
        if (tutor is null || !tutor.IsAvailable)
        {
            return ServiceResult<StudentRequestDto>.NotFound("Репетитор недоступен.");
        }

        var level = CefrLevels.Normalize(request.LevelCode);
        if (level.Length == 0 || tutor.Levels.All(l => l.LevelCode != level))
        {
            return ServiceResult<StudentRequestDto>.Conflict(
                "Выбранный уровень не входит в список уровней репетитора.");
        }

        if (tutor.UserId is null || pupil.UserId is null)
        {
            return ServiceResult<StudentRequestDto>.Conflict(
                "Профиль участника не привязан к учётной записи.");
        }

        TutorInviteEntity? invite = null;
        if (!string.IsNullOrWhiteSpace(request.InviteToken))
        {
            invite = await _db.TutorInvites
                .Include(i => i.Tutor).ThenInclude(t => t.Levels)
                .FirstOrDefaultAsync(i => i.Token == request.InviteToken.Trim());
        }
        else if (!string.IsNullOrWhiteSpace(request.InviteCode))
        {
            var code = request.InviteCode.Trim().ToUpperInvariant();
            invite = await _db.TutorInvites
                .Include(i => i.Tutor).ThenInclude(t => t.Levels)
                .FirstOrDefaultAsync(i => i.Code == code);
        }

        if ((!string.IsNullOrWhiteSpace(request.InviteToken) ||
             !string.IsNullOrWhiteSpace(request.InviteCode)) &&
            (invite is null || invite.TutorId != tutor.Id || !TutorInviteRepository.IsUsable(invite)))
        {
            return ServiceResult<StudentRequestDto>.NotFound("Приглашение недействительно.");
        }

        if (await _db.TutorStudentLinks.AnyAsync(l =>
                l.TutorId == tutor.Id && l.PupilId == pupil.Id && l.IsActive))
        {
            return ServiceResult<StudentRequestDto>.Conflict("Вы уже учитесь у этого репетитора.");
        }

        if (await _db.TutorStudentRequests.AnyAsync(r =>
                r.TutorId == tutor.Id && r.PupilId == pupil.Id &&
                (r.Status == "Pending" || r.Status == "Declined")))
        {
            return ServiceResult<StudentRequestDto>.Conflict(
                "Запрос уже существует. Откройте переписку с репетитором.");
        }

        var now = DateTime.UtcNow;
        var useTransaction = _db.Database.IsRelational();
        await using var transaction = useTransaction
            ? await _db.Database.BeginTransactionAsync()
            : null;
        try
        {
            var conversation = await DirectConversationFactory.GetOrCreateAsync(
                _db, userId, tutor.UserId.Value, now);

            if (invite?.Type == "Personal")
            {
                invite.UsedAt = now;
                invite.UsedByPupilId = pupil.Id;
            }

            var entity = new TutorStudentRequestEntity
            {
                TutorId = tutor.Id,
                PupilId = pupil.Id,
                Goal = request.Goal.Trim(),
                LevelCode = level,
                Status = "Pending",
                Conversation = conversation,
                InviteId = invite?.Id,
                CreatedAt = now
            };
            _db.TutorStudentRequests.Add(entity);
            await _db.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }

            entity.Tutor = tutor;
            entity.Pupil = pupil;
            return ServiceResult<StudentRequestDto>.Ok(Map(entity));
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }
            throw;
        }
    }

    public Task<ServiceResult<StudentRequestDto>> AcceptAsync(int userId, int requestId) =>
        SetStatusAsync(userId, requestId, accept: true);

    public Task<ServiceResult<StudentRequestDto>> DeclineAsync(int userId, int requestId) =>
        SetStatusAsync(userId, requestId, accept: false);

    public async Task<ServiceResult<StudentRequestDto>> GetByConversationAsync(
        int userId, int conversationId)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        var pupilId = await ResolvePupilIdAsync(userId);
        if (tutorId is null && pupilId is null)
        {
            return ServiceResult<StudentRequestDto>.NotFound("Запрос не найден.");
        }

        var request = await _db.TutorStudentRequests
            .AsNoTracking()
            .Include(r => r.Tutor)
            .Include(r => r.Pupil)
            .Where(r => r.ConversationId == conversationId &&
                        ((tutorId != null && r.TutorId == tutorId.Value) ||
                         (pupilId != null && r.PupilId == pupilId.Value)))
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id)
            .FirstOrDefaultAsync();

        return request is null
            ? ServiceResult<StudentRequestDto>.NotFound("Запрос не найден.")
            : ServiceResult<StudentRequestDto>.Ok(Map(request));
    }

    public async Task<ServiceResult> EndTutoringAsync(int userId, int tutorId, string reason)
    {
        var pupil = await _db.Pupils.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId);
        if (pupil is null)
        {
            return ServiceResult.Forbidden("Учётная запись не привязана к ученику.");
        }

        var link = await _db.TutorStudentLinks.FirstOrDefaultAsync(l =>
            l.TutorId == tutorId && l.PupilId == pupil.Id && l.IsActive);
        if (link is null)
        {
            return ServiceResult.NotFound("Активное обучение у этого репетитора не найдено.");
        }

        var tutor = await _db.Tutors.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tutorId);
        if (tutor?.UserId is null)
        {
            return ServiceResult.Conflict("Профиль репетитора не привязан к учётной записи.");
        }

        var now = DateTime.UtcNow;
        var useTransaction = _db.Database.IsRelational();
        await using var transaction = useTransaction
            ? await _db.Database.BeginTransactionAsync()
            : null;
        try
        {
            link.IsActive = false;
            link.EndedAt = now;

            var memberships = await _db.GroupMembers
                .Include(m => m.Group)
                .Where(m => m.PupilId == pupil.Id && m.Group.TutorId == tutorId)
                .ToListAsync();
            _db.GroupMembers.RemoveRange(memberships);

            var conversation = await DirectConversationFactory.GetOrCreateAsync(
                _db, userId, tutor.UserId.Value, now);
            _db.Messages.Add(new MessageEntity
            {
                Conversation = conversation,
                SenderUserId = userId,
                Body = TutorPupil.Application.Resources.ApiText.Get($"Обучение прекращено. Причина: {reason.Trim()}"),
                SentAt = now
            });

            await _db.SaveChangesAsync();
            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }
            return ServiceResult.Ok();
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }
            throw;
        }
    }

    private async Task<ServiceResult<StudentRequestDto>> SetStatusAsync(
        int userId, int requestId, bool accept)
    {
        var tutorId = await ResolveTutorIdAsync(userId);
        if (tutorId is null)
        {
            return ServiceResult<StudentRequestDto>.Forbidden(
                "Учётная запись не привязана к преподавателю.");
        }

        var useTransaction = _db.Database.IsRelational();
        await using var transaction = useTransaction
            ? await _db.Database.BeginTransactionAsync()
            : null;
        try
        {
            var request = await _db.TutorStudentRequests
                .Include(r => r.Tutor)
                .Include(r => r.Pupil)
                .FirstOrDefaultAsync(r => r.Id == requestId && r.TutorId == tutorId.Value);
            if (request is null)
            {
                return ServiceResult<StudentRequestDto>.NotFound("Запрос не найден.");
            }

            if (accept)
            {
                if (request.Status == "Accepted")
                {
                    return ServiceResult<StudentRequestDto>.Ok(Map(request));
                }

                var now = DateTime.UtcNow;
                if (useTransaction)
                {
                    var changed = await _db.TutorStudentRequests
                        .Where(r => r.Id == request.Id && r.Status != "Accepted")
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(r => r.Status, "Accepted")
                            .SetProperty(r => r.RespondedAt, now));
                    await _db.Entry(request).ReloadAsync();
                    if (changed == 0)
                    {
                        return ServiceResult<StudentRequestDto>.Ok(Map(request));
                    }
                }
                else
                {
                    request.Status = "Accepted";
                    request.RespondedAt = now;
                }

                var link = await _db.TutorStudentLinks.FirstOrDefaultAsync(l =>
                    l.TutorId == request.TutorId && l.PupilId == request.PupilId);
                if (link is null)
                {
                    _db.TutorStudentLinks.Add(new TutorStudentLinkEntity
                    {
                        TutorId = request.TutorId,
                        PupilId = request.PupilId,
                        IsActive = true,
                        StartedAt = now
                    });
                }
                else
                {
                    if (!link.IsActive)
                    {
                        link.StartedAt = now;
                    }
                    link.IsActive = true;
                    link.EndedAt = null;
                }

                await _db.SaveChangesAsync();
                if (transaction is not null)
                {
                    await transaction.CommitAsync();
                }
                return ServiceResult<StudentRequestDto>.Ok(Map(request));
            }

            if (request.Status == "Declined")
            {
                return ServiceResult<StudentRequestDto>.Ok(Map(request));
            }

            if (request.Status == "Accepted")
            {
                return ServiceResult<StudentRequestDto>.Conflict(
                    "Принятый запрос нельзя отклонить.");
            }

            var declinedAt = DateTime.UtcNow;
            if (useTransaction)
            {
                await _db.TutorStudentRequests
                    .Where(r => r.Id == request.Id && r.Status == "Pending")
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(r => r.Status, "Declined")
                        .SetProperty(r => r.RespondedAt, declinedAt));
                await _db.Entry(request).ReloadAsync();
                if (request.Status == "Accepted")
                {
                    return ServiceResult<StudentRequestDto>.Conflict(
                        "Принятый запрос нельзя отклонить.");
                }
            }
            else
            {
                request.Status = "Declined";
                request.RespondedAt = declinedAt;
                await _db.SaveChangesAsync();
            }

            if (transaction is not null)
            {
                await transaction.CommitAsync();
            }
            return ServiceResult<StudentRequestDto>.Ok(Map(request));
        }
        catch
        {
            if (transaction is not null)
            {
                await transaction.RollbackAsync();
            }
            throw;
        }
    }

    private async Task<int?> ResolveTutorIdAsync(int userId) =>
        await _db.Tutors.Where(t => t.UserId == userId).Select(t => (int?)t.Id).FirstOrDefaultAsync();

    private async Task<int?> ResolvePupilIdAsync(int userId) =>
        await _db.Pupils.Where(p => p.UserId == userId).Select(p => (int?)p.Id).FirstOrDefaultAsync();

    private static StudentRequestDto Map(TutorStudentRequestEntity request) =>
        new(
            request.Id,
            request.TutorId,
            request.PupilId,
            request.Tutor.Name,
            request.Pupil.Name,
            request.Goal,
            request.LevelCode,
            request.Status,
            request.ConversationId,
            request.CreatedAt,
            request.RespondedAt);

    private static int LevelOrder(string code) =>
        CefrLevels.All.ToList().FindIndex(x => x.Code == code);
}

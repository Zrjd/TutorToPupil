using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class ConversationRepository : IConversationService
    {
        private const string KindDirect = "Direct";
        private const string KindGroup = "Group";
        private const int MaxMessageLimit = 100;

        private readonly AppDbContext _db;

        public ConversationRepository(AppDbContext db) => _db = db;

        public async Task<ServiceResult<List<ConversationListItemDto>>> GetMineAsync(int userId)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            var pupilId = await ResolvePupilIdAsync(userId);
            if (tutorId is null && pupilId is null)
            {
                return ServiceResult<List<ConversationListItemDto>>.Forbidden(
                    "Учётная запись не привязана ни к преподавателю, ни к ученику.");
            }

            var groupIds = new List<int>();
            if (tutorId is not null)
            {
                groupIds.AddRange(await _db.Groups
                    .AsNoTracking()
                    .Where(g => g.TutorId == tutorId.Value)
                    .Select(g => g.Id)
                    .ToListAsync());
            }

            if (pupilId is not null)
            {
                groupIds.AddRange(await _db.GroupMembers
                    .AsNoTracking()
                    .Where(m => m.PupilId == pupilId.Value)
                    .Select(m => m.GroupId)
                    .ToListAsync());
            }

            groupIds = groupIds.Distinct().ToList();

            var conversations = await _db.Conversations
                .AsNoTracking()
                .Include(c => c.Group)
                .Where(c =>
                    (c.Kind == KindDirect && c.Participants.Any(p => p.UserId == userId)) ||
                    (c.Kind == KindGroup && c.GroupId != null && groupIds.Contains(c.GroupId.Value)))
                .OrderByDescending(c => c.CreatedAt)
                .ThenByDescending(c => c.Id)
                .ToListAsync();

            if (conversations.Count == 0)
            {
                return ServiceResult<List<ConversationListItemDto>>.Ok(new List<ConversationListItemDto>());
            }

            var conversationIds = conversations.Select(c => c.Id).ToList();

            var messages = await _db.Messages
                .AsNoTracking()
                .Where(m => conversationIds.Contains(m.ConversationId))
                .ToListAsync();
            var lastMessages = messages
                .GroupBy(m => m.ConversationId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.Id).First());

            var directIds = conversations
                .Where(c => c.Kind == KindDirect)
                .Select(c => c.Id)
                .ToList();
            var otherNames = await _db.ConversationParticipants
                .AsNoTracking()
                .Where(p => directIds.Contains(p.ConversationId) && p.UserId != userId)
                .Select(p => new
                {
                    p.ConversationId,
                    Name = p.User.FullName ?? p.User.UserName ?? p.User.Email
                })
                .ToListAsync();
            var titles = otherNames
                .GroupBy(p => p.ConversationId)
                .ToDictionary(g => g.Key, g => g.First().Name);

            var items = conversations.Select(c =>
            {
                string? title = c.Kind == KindGroup
                    ? c.Group?.Name
                    : titles.GetValueOrDefault(c.Id);
                MessageDto? last = lastMessages.TryGetValue(c.Id, out var message)
                    ? MapMessage(message)
                    : null;

                return new ConversationListItemDto(
                    c.Id, c.Kind, c.GroupId, title, c.CreatedAt, last);
            }).ToList();

            return ServiceResult<List<ConversationListItemDto>>.Ok(items);
        }

        public async Task<ServiceResult<ConversationDetailDto>> GetDetailAsync(
            int userId, int conversationId)
        {
            var conversation = await LoadConversationAsync(conversationId);
            if (conversation is null || !await CanAccessAsync(userId, conversation))
            {
                return ServiceResult<ConversationDetailDto>.NotFound("Диалог не найден.");
            }

            await SyncGroupParticipantsAsync(conversation);

            return ServiceResult<ConversationDetailDto>.Ok(
                await BuildDetailAsync(conversation));
        }

        public async Task<ServiceResult<ConversationDetailDto>> CreateDirectAsync(
            int userId, CreateDirectConversationRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<ConversationDetailDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var pupil = await _db.Pupils
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PupilId);
            if (pupil is null)
            {
                return ServiceResult<ConversationDetailDto>.NotFound("Ученик не найден.");
            }

            if (pupil.UserId is null)
            {
                return ServiceResult<ConversationDetailDto>.Conflict(
                    "Учётная запись ученика не привязана к профилю.");
            }

            var candidates = await _db.Conversations
                .Include(c => c.Participants)
                .Where(c => c.Kind == KindDirect && c.Participants.Any(p => p.UserId == userId))
                .ToListAsync();

            var existing = candidates.FirstOrDefault(c =>
                c.Participants.Count == 2 && c.Participants.Any(p => p.UserId == pupil.UserId));
            if (existing is not null)
            {
                return ServiceResult<ConversationDetailDto>.Ok(
                    await BuildDetailAsync(existing));
            }

            var conversation = new ConversationEntity
            {
                Kind = KindDirect,
                CreatedByUserId = userId,
                CreatedAt = DateTime.UtcNow
            };
            conversation.Participants.Add(new ConversationParticipantEntity
            {
                UserId = userId,
                JoinedAt = conversation.CreatedAt
            });
            conversation.Participants.Add(new ConversationParticipantEntity
            {
                UserId = pupil.UserId.Value,
                JoinedAt = conversation.CreatedAt
            });

            _db.Conversations.Add(conversation);
            await _db.SaveChangesAsync();

            return ServiceResult<ConversationDetailDto>.Ok(
                await BuildDetailAsync(conversation));
        }

        public async Task<ServiceResult<ConversationDetailDto>> CreateGroupAsync(
            int userId, CreateGroupConversationRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<ConversationDetailDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var group = await _db.Groups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == request.GroupId && g.TutorId == tutorId.Value);
            if (group is null)
            {
                return ServiceResult<ConversationDetailDto>.NotFound("Группа не найдена.");
            }

            var conversation = await _db.Conversations
                .Include(c => c.Group)
                .FirstOrDefaultAsync(c => c.Kind == KindGroup && c.GroupId == group.Id);
            if (conversation is null)
            {
                conversation = new ConversationEntity
                {
                    Kind = KindGroup,
                    GroupId = group.Id,
                    CreatedByUserId = userId,
                    CreatedAt = DateTime.UtcNow
                };

                _db.Conversations.Add(conversation);
                await _db.SaveChangesAsync();
            }

            await SyncGroupParticipantsAsync(conversation);

            return ServiceResult<ConversationDetailDto>.Ok(
                await BuildDetailAsync(conversation));
        }

        public async Task<ServiceResult<List<MessageDto>>> GetMessagesAsync(
            int userId, int conversationId, int? beforeMessageId, int limit)
        {
            var conversation = await LoadConversationAsync(conversationId);
            if (conversation is null || !await CanAccessAsync(userId, conversation))
            {
                return ServiceResult<List<MessageDto>>.NotFound("Диалог не найден.");
            }

            await SyncGroupParticipantsAsync(conversation);

            var take = Math.Clamp(limit, 1, MaxMessageLimit);

            var query = _db.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == conversationId);
            if (beforeMessageId is not null)
            {
                query = query.Where(m => m.Id < beforeMessageId.Value);
            }

            var messages = await query
                .OrderByDescending(m => m.Id)
                .Take(take)
                .ToListAsync();
            messages.Reverse();

            return ServiceResult<List<MessageDto>>.Ok(
                messages.Select(MapMessage).ToList());
        }

        public async Task<ServiceResult<MessageDto>> SendMessageAsync(
            int userId, int conversationId, SendMessageRequest request)
        {
            var conversation = await LoadConversationAsync(conversationId);
            if (conversation is null || !await CanAccessAsync(userId, conversation))
            {
                return ServiceResult<MessageDto>.NotFound("Диалог не найден.");
            }

            var body = request.Body.Trim();
            if (body.Length == 0)
            {
                return ServiceResult<MessageDto>.Conflict("Сообщение не может быть пустым.");
            }

            await SyncGroupParticipantsAsync(conversation);

            var message = new MessageEntity
            {
                ConversationId = conversation.Id,
                SenderUserId = userId,
                Body = body,
                SentAt = DateTime.UtcNow
            };

            _db.Messages.Add(message);
            await _db.SaveChangesAsync();

            return ServiceResult<MessageDto>.Ok(MapMessage(message));
        }

        private async Task<ConversationEntity?> LoadConversationAsync(int conversationId) =>
            await _db.Conversations
                .Include(c => c.Group)
                .FirstOrDefaultAsync(c => c.Id == conversationId);

        private async Task<bool> CanAccessAsync(int userId, ConversationEntity conversation)
        {
            if (conversation.Kind == KindDirect)
            {
                return await _db.ConversationParticipants
                    .AnyAsync(p => p.ConversationId == conversation.Id && p.UserId == userId);
            }

            if (conversation.GroupId is null)
            {
                return false;
            }

            var tutorId = await ResolveTutorIdAsync(userId);
            var groupTutorId = conversation.Group?.TutorId ??
                await _db.Groups
                    .Where(g => g.Id == conversation.GroupId.Value)
                    .Select(g => (int?)g.TutorId)
                    .FirstOrDefaultAsync();
            if (tutorId is not null && groupTutorId == tutorId)
            {
                return true;
            }

            var pupilId = await ResolvePupilIdAsync(userId);
            return pupilId is not null && await _db.GroupMembers
                .AnyAsync(m => m.GroupId == conversation.GroupId.Value && m.PupilId == pupilId.Value);
        }

        private async Task SyncGroupParticipantsAsync(ConversationEntity conversation)
        {
            if (conversation.Kind != KindGroup || conversation.GroupId is null)
            {
                return;
            }

            var expected = new HashSet<int>();
            var groupTutorUserId = await _db.Groups
                .Where(g => g.Id == conversation.GroupId.Value)
                .Select(g => g.Tutor.UserId)
                .FirstOrDefaultAsync();
            if (groupTutorUserId is not null)
            {
                expected.Add(groupTutorUserId.Value);
            }

            var pupilUserIds = await _db.GroupMembers
                .Where(m => m.GroupId == conversation.GroupId.Value && m.Pupil.UserId != null)
                .Select(m => m.Pupil.UserId!.Value)
                .ToListAsync();
            expected.UnionWith(pupilUserIds);

            var participants = await _db.ConversationParticipants
                .Where(p => p.ConversationId == conversation.Id)
                .ToListAsync();

            var changed = false;
            foreach (var stale in participants.Where(p => !expected.Contains(p.UserId)).ToList())
            {
                _db.ConversationParticipants.Remove(stale);
                changed = true;
            }

            var current = participants.Select(p => p.UserId).ToHashSet();
            foreach (var missing in expected.Where(id => !current.Contains(id)))
            {
                _db.ConversationParticipants.Add(new ConversationParticipantEntity
                {
                    ConversationId = conversation.Id,
                    UserId = missing,
                    JoinedAt = DateTime.UtcNow
                });
                changed = true;
            }

            if (changed)
            {
                await _db.SaveChangesAsync();
            }
        }

        private async Task<ConversationDetailDto> BuildDetailAsync(ConversationEntity conversation)
        {
            var participants = await _db.ConversationParticipants
                .AsNoTracking()
                .Where(p => p.ConversationId == conversation.Id)
                .OrderBy(p => p.JoinedAt)
                .ThenBy(p => p.UserId)
                .Select(p => new ConversationParticipantDto(
                    p.ConversationId,
                    p.UserId,
                    p.User.FullName ?? p.User.UserName ?? p.User.Email,
                    p.JoinedAt))
                .ToListAsync();

            return new ConversationDetailDto(MapConversation(conversation), participants);
        }

        private async Task<int?> ResolveTutorIdAsync(int userId) =>
            await _db.Tutors
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

        private async Task<int?> ResolvePupilIdAsync(int userId) =>
            await _db.Pupils
                .Where(p => p.UserId == userId)
                .Select(p => (int?)p.Id)
                .FirstOrDefaultAsync();

        private static ConversationDto MapConversation(ConversationEntity conversation) =>
            new(
                conversation.Id,
                conversation.Kind,
                conversation.GroupId,
                conversation.CreatedByUserId,
                conversation.CreatedAt);

        private static MessageDto MapMessage(MessageEntity message) =>
            new(
                message.Id,
                message.ConversationId,
                message.SenderUserId,
                message.Body,
                message.SentAt);
    }
}

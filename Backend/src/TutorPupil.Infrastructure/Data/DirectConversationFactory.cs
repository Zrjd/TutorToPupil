using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

internal static class DirectConversationFactory
{
    public static async Task<ConversationEntity?> FindAsync(AppDbContext db, int userId, int otherUserId)
    {
        var candidates = await db.Conversations
            .Include(c => c.Participants)
            .Where(c => c.Kind == "Direct" && c.Participants.Any(p => p.UserId == userId))
            .ToListAsync();

        return candidates.FirstOrDefault(c =>
            c.Participants.Count == 2 &&
            c.Participants.Any(p => p.UserId == userId) &&
            c.Participants.Any(p => p.UserId == otherUserId));
    }

    public static async Task<ConversationEntity> GetOrCreateAsync(
        AppDbContext db, int userId, int otherUserId, DateTime now)
    {
        var existing = await FindAsync(db, userId, otherUserId);
        if (existing is not null)
        {
            return existing;
        }

        var conversation = new ConversationEntity
        {
            Kind = "Direct",
            CreatedByUserId = userId,
            CreatedAt = now
        };
        conversation.Participants.Add(new ConversationParticipantEntity
        {
            UserId = userId,
            JoinedAt = now
        });
        conversation.Participants.Add(new ConversationParticipantEntity
        {
            UserId = otherUserId,
            JoinedAt = now
        });

        db.Conversations.Add(conversation);
        return conversation;
    }
}

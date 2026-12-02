using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class ConversationRepositoryTests
{
    private const int TutorUserId = 10;
    private const int PupilUserId = 20;
    private const int StrangerUserId = 30;

    private static async Task<(AppDbContext Db, ConversationRepository Repository,
        TutorEntity Tutor, PupilEntity Pupil, GroupEntity Group)> CreateAsync()
    {
        var db = TestDbContextFactory.Create();

        db.Users.AddRange(
            new UserEntity { Id = TutorUserId, UserName = "tutor", FullName = "Tutor One" },
            new UserEntity { Id = PupilUserId, UserName = "pupil", FullName = "Pupil One" },
            new UserEntity { Id = StrangerUserId, UserName = "stranger", FullName = "Stranger" });

        var tutor = new TutorEntity { Name = "Tutor One", Subject = "English", UserId = TutorUserId };
        var pupil = new PupilEntity
        {
            Name = "Pupil One", Grade = 5, ContactInfo = string.Empty, UserId = PupilUserId
        };
        db.Tutors.Add(tutor);
        db.Pupils.Add(pupil);
        await db.SaveChangesAsync();

        var group = new GroupEntity { TutorId = tutor.Id, Name = "Beginners", CreatedAt = DateTime.UtcNow };
        db.Groups.Add(group);
        await db.SaveChangesAsync();

        db.GroupMembers.Add(new GroupMemberEntity
        {
            GroupId = group.Id, PupilId = pupil.Id, JoinedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        return (db, new ConversationRepository(db), tutor, pupil, group);
    }

    [Fact]
    public async Task CreateDirectAsync_creates_conversation_and_returns_existing_on_retry()
    {
        var (db, repository, _, pupil, _) = await CreateAsync();
        await using var _db = db;

        var first = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(pupil.Id));
        var second = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(pupil.Id));

        Assert.True(first.IsSuccess);
        Assert.Equal(2, first.Value!.Participants.Count);
        Assert.Equal(first.Value.Conversation.Id, second.Value!.Conversation.Id);
        Assert.Equal(1, await _db.Conversations.CountAsync());
    }

    [Fact]
    public async Task CreateDirectAsync_with_unlinked_pupil_returns_conflict()
    {
        var (db, repository, _, _, _) = await CreateAsync();
        await using var _db = db;

        var unlinked = new PupilEntity { Name = "Bob", Grade = 6, ContactInfo = string.Empty };
        _db.Pupils.Add(unlinked);
        await _db.SaveChangesAsync();

        var result = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(unlinked.Id));

        Assert.Equal(ServiceErrorKind.Conflict, result.Error);
    }

    [Fact]
    public async Task CreateDirectAsync_with_unknown_pupil_returns_not_found()
    {
        var (db, repository, _, _, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(999));

        Assert.Equal(ServiceErrorKind.NotFound, result.Error);
    }

    [Fact]
    public async Task CreateGroupAsync_creates_chat_and_syncs_members()
    {
        var (db, repository, _, pupil, group) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateGroupAsync(
            TutorUserId, new CreateGroupConversationRequest(group.Id));

        Assert.True(created.IsSuccess);
        Assert.Equal("Group", created.Value!.Conversation.Kind);
        Assert.Equal(
            new[] { TutorUserId, PupilUserId },
            created.Value.Participants.Select(p => p.UserId).OrderBy(id => id));

        _db.GroupMembers.RemoveRange(_db.GroupMembers);
        await _db.SaveChangesAsync();

        var lostAccess = await repository.GetDetailAsync(PupilUserId, created.Value.Conversation.Id);
        var stillHasAccess = await repository.GetDetailAsync(TutorUserId, created.Value.Conversation.Id);

        Assert.Equal(ServiceErrorKind.NotFound, lostAccess.Error);
        Assert.True(stillHasAccess.IsSuccess);
        Assert.Single(stillHasAccess.Value!.Participants);
    }

    [Fact]
    public async Task SendMessageAsync_and_GetMessagesAsync_respect_order_before_and_limit()
    {
        var (db, repository, _, pupil, _) = await CreateAsync();
        await using var _db = db;

        var direct = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(pupil.Id));
        var conversationId = direct.Value!.Conversation.Id;

        var first = await repository.SendMessageAsync(
            TutorUserId, conversationId, new SendMessageRequest(" first "));
        var second = await repository.SendMessageAsync(
            PupilUserId, conversationId, new SendMessageRequest("second"));

        var all = await repository.GetMessagesAsync(TutorUserId, conversationId, null, 50);
        var before = await repository.GetMessagesAsync(
            TutorUserId, conversationId, second.Value!.Id, 50);
        var limited = await repository.GetMessagesAsync(TutorUserId, conversationId, null, 1);

        Assert.True(first.IsSuccess);
        Assert.Equal("first", first.Value!.Body);
        Assert.Equal(new[] { "first", "second" }, all.Value!.Select(m => m.Body));
        Assert.Equal(new[] { "first" }, before.Value!.Select(m => m.Body));
        Assert.Equal(new[] { "second" }, limited.Value!.Select(m => m.Body));
    }

    [Fact]
    public async Task Messages_are_hidden_from_strangers()
    {
        var (db, repository, _, pupil, _) = await CreateAsync();
        await using var _db = db;

        var direct = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(pupil.Id));
        var conversationId = direct.Value!.Conversation.Id;

        var read = await repository.GetMessagesAsync(StrangerUserId, conversationId, null, 50);
        var send = await repository.SendMessageAsync(
            StrangerUserId, conversationId, new SendMessageRequest("hi"));

        Assert.Equal(ServiceErrorKind.NotFound, read.Error);
        Assert.Equal(ServiceErrorKind.NotFound, send.Error);
    }

    [Fact]
    public async Task GetMineAsync_returns_direct_and_group_chats_with_titles_and_last_message()
    {
        var (db, repository, _, pupil, group) = await CreateAsync();
        await using var _db = db;

        var direct = await repository.CreateDirectAsync(
            TutorUserId, new CreateDirectConversationRequest(pupil.Id));
        await repository.CreateGroupAsync(
            TutorUserId, new CreateGroupConversationRequest(group.Id));
        await repository.SendMessageAsync(
            TutorUserId, direct.Value!.Conversation.Id, new SendMessageRequest("hello"));

        var result = await repository.GetMineAsync(TutorUserId);
        var stranger = await repository.GetMineAsync(StrangerUserId);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Count);
        Assert.Contains(result.Value, c =>
            c.Kind == "Direct" && c.Title == "Pupil One" && c.LastMessage?.Body == "hello");
        Assert.Contains(result.Value, c => c.Kind == "Group" && c.Title == "Beginners");
        Assert.Equal(ServiceErrorKind.Forbidden, stranger.Error);
    }
}

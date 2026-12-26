using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class GroupRepositoryTests
{
    private const int UserId = 7;
    private const int OtherUserId = 8;

    private static async Task<(AppDbContext Db, GroupRepository Repository, TutorEntity Tutor)>
        CreateAsync()
    {
        var db = TestDbContextFactory.Create();
        var tutor = new TutorEntity { Name = "Anna", Subject = "English", UserId = UserId };
        db.Tutors.Add(tutor);
        await db.SaveChangesAsync();

        return (db, new GroupRepository(db), tutor);
    }

    [Fact]
    public async Task GetByUserIdAsync_returns_own_groups_and_respects_archived()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        var other = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(other);
        await _db.SaveChangesAsync();

        _db.Groups.AddRange(
            new GroupEntity { TutorId = tutor.Id, Name = "Active", CreatedAt = DateTime.UtcNow },
            new GroupEntity
            {
                TutorId = tutor.Id, Name = "Archived", CreatedAt = DateTime.UtcNow, IsArchived = true
            },
            new GroupEntity { TutorId = other.Id, Name = "Foreign", CreatedAt = DateTime.UtcNow });
        await _db.SaveChangesAsync();

        var active = await repository.GetByUserIdAsync(UserId, includeArchived: false);
        var all = await repository.GetByUserIdAsync(UserId, includeArchived: true);

        Assert.True(active.IsSuccess);
        Assert.Equal(new[] { "Active" }, active.Value!.Select(g => g.Name));
        Assert.Equal(new[] { "Active", "Archived" }, all.Value!.Select(g => g.Name));
    }

    [Fact]
    public async Task GetByUserIdAsync_without_linked_tutor_returns_forbidden()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.GetByUserIdAsync(OtherUserId, includeArchived: false);

        Assert.Equal(ServiceErrorKind.Forbidden, result.Error);
    }

    [Fact]
    public async Task CreateAsync_trims_name_and_returns_group()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.CreateAsync(UserId, new CreateGroupRequest("  Beginners  "));

        Assert.True(result.IsSuccess);
        Assert.Equal("Beginners", result.Value!.Name);
        Assert.False(result.Value.IsArchived);
        Assert.Equal(1, await _db.Groups.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_rejects_foreign_group_as_not_found()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var other = new TutorEntity { Name = "Bob", Subject = "German", UserId = OtherUserId };
        _db.Tutors.Add(other);
        await _db.SaveChangesAsync();

        var foreign = new GroupEntity
        {
            TutorId = other.Id, Name = "Foreign", CreatedAt = DateTime.UtcNow
        };
        _db.Groups.Add(foreign);
        await _db.SaveChangesAsync();

        var result = await repository.UpdateAsync(
            UserId, foreign.Id, new UpdateGroupRequest("Renamed"));

        Assert.Equal(ServiceErrorKind.NotFound, result.Error);
    }

    [Fact]
    public async Task ArchiveAsync_twice_returns_conflict()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var created = await repository.CreateAsync(UserId, new CreateGroupRequest("Beginners"));

        var first = await repository.ArchiveAsync(UserId, created.Value!.Id);
        var second = await repository.ArchiveAsync(UserId, created.Value.Id);

        Assert.True(first.IsSuccess);
        Assert.Equal(ServiceErrorKind.Conflict, second.Error);
        Assert.True((await _db.Groups.SingleAsync()).IsArchived);
    }

    [Fact]
    public async Task AddMemberAsync_adds_pupil_and_rejects_duplicate()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var pupil = new PupilEntity { Name = "Ann", Grade = 5, ContactInfo = string.Empty };
        _db.Pupils.Add(pupil);
        await _db.SaveChangesAsync();
        _db.TutorStudentLinks.Add(new TutorStudentLinkEntity
        {
            TutorId = (await _db.Tutors.FirstAsync(t => t.UserId == UserId)).Id,
            PupilId = pupil.Id,
            IsActive = true,
            StartedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var group = await repository.CreateAsync(UserId, new CreateGroupRequest("Beginners"));

        var result = await repository.AddMemberAsync(
            UserId, group.Value!.Id, new AddGroupMemberRequest(pupil.Id));
        var duplicate = await repository.AddMemberAsync(
            UserId, group.Value.Id, new AddGroupMemberRequest(pupil.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(pupil.Id, result.Value!.PupilId);
        Assert.Equal("Ann", result.Value.PupilName);
        Assert.Equal(ServiceErrorKind.Conflict, duplicate.Error);
    }

    [Fact]
    public async Task AddMemberAsync_with_unknown_pupil_returns_not_found()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var group = await repository.CreateAsync(UserId, new CreateGroupRequest("Beginners"));

        var result = await repository.AddMemberAsync(
            UserId, group.Value!.Id, new AddGroupMemberRequest(999));

        Assert.Equal(ServiceErrorKind.NotFound, result.Error);
    }

    [Fact]
    public async Task RemoveMemberAsync_removes_member_and_reports_missing()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var pupil = new PupilEntity { Name = "Ann", Grade = 5, ContactInfo = string.Empty };
        _db.Pupils.Add(pupil);
        await _db.SaveChangesAsync();
        _db.TutorStudentLinks.Add(new TutorStudentLinkEntity
        {
            TutorId = (await _db.Tutors.FirstAsync(t => t.UserId == UserId)).Id,
            PupilId = pupil.Id,
            IsActive = true,
            StartedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var group = await repository.CreateAsync(UserId, new CreateGroupRequest("Beginners"));
        await repository.AddMemberAsync(
            UserId, group.Value!.Id, new AddGroupMemberRequest(pupil.Id));

        var removed = await repository.RemoveMemberAsync(UserId, group.Value.Id, pupil.Id);
        var again = await repository.RemoveMemberAsync(UserId, group.Value.Id, pupil.Id);

        Assert.True(removed.IsSuccess);
        Assert.Equal(ServiceErrorKind.NotFound, again.Error);
        Assert.Empty(_db.GroupMembers);
    }
}

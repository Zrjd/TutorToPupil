using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class TutoringNetworkRepositoryTests
{
    private const int TutorUserId = 10;
    private const int PupilUserId = 20;
    private const int OtherPupilUserId = 21;

    private static async Task<(AppDbContext Db, TutorEntity Tutor, PupilEntity Pupil, PupilEntity OtherPupil)>
        CreateAsync(bool available = false, bool withLevels = true)
    {
        var db = TestDbContextFactory.Create();
        db.Users.AddRange(
            new UserEntity
            {
                Id = TutorUserId, UserName = "tutor@example.com", Email = "tutor@example.com",
                FullName = "Anna", Role = AuthRoles.Tutor, SecurityStamp = "s1"
            },
            new UserEntity
            {
                Id = PupilUserId, UserName = "pupil@example.com", Email = "pupil@example.com",
                FullName = "Bob", Role = AuthRoles.Pupil, SecurityStamp = "s2"
            },
            new UserEntity
            {
                Id = OtherPupilUserId, UserName = "other@example.com", Email = "other@example.com",
                FullName = "Cara", Role = AuthRoles.Pupil, SecurityStamp = "s3"
            });

        var tutor = new TutorEntity
        {
            Name = "Anna",
            Bio = "English tutor",
            UserId = TutorUserId,
            IsAvailable = available
        };
        if (withLevels)
        {
            tutor.Levels.Add(new TutorLevelEntity { LevelCode = "A1" });
            tutor.Levels.Add(new TutorLevelEntity { LevelCode = "B1" });
        }

        var pupil = new PupilEntity { Name = "Bob", UserId = PupilUserId, ContactInfo = "pupil@example.com" };
        var otherPupil = new PupilEntity { Name = "Cara", UserId = OtherPupilUserId, ContactInfo = "other@example.com" };
        db.Tutors.Add(tutor);
        db.Pupils.AddRange(pupil, otherPupil);
        await db.SaveChangesAsync();
        return (db, tutor, pupil, otherPupil);
    }

    [Fact]
    public async Task Update_profile_normalizes_levels_and_catalog_hides_unavailable()
    {
        var (db, tutor, _, _) = await CreateAsync();
        await using var _db = db;
        var profiles = new TutorProfileRepository(db);

        var updated = await profiles.UpdateAsync(TutorUserId, new UpdateTutorProfileRequest(
            "  Anna K. ", "  Friendly  ", new List<string> { "c2", "A1", "a1" }));

        Assert.True(updated.IsSuccess);
        Assert.Equal("Anna K.", updated.Value!.Name);
        Assert.Equal("Friendly", updated.Value.Bio);
        Assert.Equal(new[] { "A1", "C2" }, updated.Value.Levels);

        var hidden = await profiles.GetCatalogAsync();
        Assert.Empty(hidden.Value!);

        var enabled = await profiles.SetAvailabilityAsync(TutorUserId, true);
        Assert.True(enabled.IsSuccess);
        Assert.True(enabled.Value!.IsAvailable);

        var catalog = await profiles.GetCatalogAsync();
        Assert.Single(catalog.Value!);
        Assert.Equal(tutor.Id, catalog.Value![0].Id);

        await profiles.SetAvailabilityAsync(TutorUserId, false);
        var afterHide = await profiles.GetCatalogAsync();
        Assert.Empty(afterHide.Value!);
        Assert.Equal(ServiceErrorKind.NotFound, (await profiles.GetCatalogItemAsync(tutor.Id)).Error);
    }

    [Fact]
    public async Task Availability_requires_a_level_and_cannot_clear_levels_while_available()
    {
        var (db, _, _, _) = await CreateAsync(available: false, withLevels: false);
        await using var _db = db;
        var profiles = new TutorProfileRepository(db);

        var enable = await profiles.SetAvailabilityAsync(TutorUserId, true);
        Assert.Equal(ServiceErrorKind.Conflict, enable.Error);

        await profiles.UpdateAsync(TutorUserId, new UpdateTutorProfileRequest(
            "Anna", "", new List<string> { "B1" }));
        await profiles.SetAvailabilityAsync(TutorUserId, true);

        var clear = await profiles.UpdateAsync(TutorUserId, new UpdateTutorProfileRequest(
            "Anna", "", new List<string>()));
        Assert.Equal(ServiceErrorKind.Conflict, clear.Error);
    }

    [Fact]
    public async Task Invites_shared_reusable_personal_single_use_revoke_and_availability()
    {
        var (db, tutor, _, _) = await CreateAsync(available: true);
        await using var _db = db;
        var invites = new TutorInviteRepository(db);
        var requests = new StudentRequestRepository(db);

        var shared = await invites.CreateAsync(TutorUserId, new CreateTutorInviteRequest("Shared"));
        var personal = await invites.CreateAsync(TutorUserId, new CreateTutorInviteRequest("Personal"));
        Assert.True(shared.IsSuccess);
        Assert.True(personal.IsSuccess);
        Assert.NotEmpty(shared.Value!.Token);
        Assert.NotEmpty(shared.Value.Code);

        var resolvedByToken = await invites.ResolveTokenAsync(PupilUserId, shared.Value.Token);
        var resolvedByCode = await invites.ResolveCodeAsync(PupilUserId, shared.Value.Code.ToLowerInvariant());
        Assert.True(resolvedByToken.IsSuccess);
        Assert.True(resolvedByCode.IsSuccess);
        Assert.Equal(tutor.Id, resolvedByCode.Value!.Id);

        var personalRequest = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Exam", "a1", personal.Value!.Token));
        Assert.True(personalRequest.IsSuccess);
        var mine = await invites.GetMineAsync(TutorUserId);
        Assert.NotNull(mine.Value!.Single(i => i.Id == personal.Value.Id).UsedAt);

        var reusedPersonal = await invites.ResolveTokenAsync(OtherPupilUserId, personal.Value.Token);
        Assert.Equal(ServiceErrorKind.NotFound, reusedPersonal.Error);

        var sharedRequest = await requests.CreateAsync(OtherPupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Travel", "B1", InviteCode: shared.Value.Code));
        Assert.True(sharedRequest.IsSuccess);
        var sharedAgain = await invites.ResolveTokenAsync(PupilUserId, shared.Value.Token);
        Assert.True(sharedAgain.IsSuccess);

        var revoked = await invites.RevokeAsync(TutorUserId, shared.Value.Id);
        Assert.True(revoked.IsSuccess);
        Assert.Equal(ServiceErrorKind.NotFound, (await invites.ResolveTokenAsync(PupilUserId, shared.Value.Token)).Error);

        var newShared = await invites.CreateAsync(TutorUserId, new CreateTutorInviteRequest("Shared"));
        await db.SaveChangesAsync();
        await new TutorProfileRepository(db).SetAvailabilityAsync(TutorUserId, false);
        Assert.Equal(ServiceErrorKind.NotFound, (await invites.ResolveTokenAsync(PupilUserId, newShared.Value!.Token)).Error);
        Assert.Equal(ServiceErrorKind.NotFound, (await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Blocked", "A1", newShared.Value.Token))).Error);
    }

    [Fact]
    public async Task Request_creates_conversation_validates_level_and_blocks_duplicates()
    {
        var (db, tutor, _, _) = await CreateAsync(available: true);
        await using var _db = db;
        var requests = new StudentRequestRepository(db);

        var wrongLevel = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Goal", "C1"));
        Assert.Equal(ServiceErrorKind.Conflict, wrongLevel.Error);

        var created = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "  Speak freely ", "a1"));
        Assert.True(created.IsSuccess);
        Assert.Equal("Speak freely", created.Value!.Goal);
        Assert.Equal("A1", created.Value.LevelCode);
        Assert.Equal("Pending", created.Value.Status);
        Assert.True(created.Value.ConversationId > 0);

        var duplicate = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Again", "A1"));
        Assert.Equal(ServiceErrorKind.Conflict, duplicate.Error);

        var tutorRequests = await requests.GetTutorRequestsAsync(TutorUserId);
        Assert.Single(tutorRequests.Value!);
        Assert.Equal("Bob", tutorRequests.Value![0].PupilName);
    }

    [Fact]
    public async Task Declined_request_can_be_accepted_and_reapplication_reuses_conversation()
    {
        var (db, tutor, pupil, _) = await CreateAsync(available: true);
        await using var _db = db;
        var requests = new StudentRequestRepository(db);

        var created = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Exam", "B1"));
        var conversationId = created.Value!.ConversationId;

        var declined = await requests.DeclineAsync(TutorUserId, created.Value.Id);
        Assert.True(declined.IsSuccess);
        Assert.Equal("Declined", declined.Value!.Status);
        Assert.Contains((await requests.GetTutorRequestsAsync(TutorUserId)).Value!, r => r.Id == created.Value.Id);

        var accepted = await requests.AcceptAsync(TutorUserId, created.Value.Id);
        Assert.True(accepted.IsSuccess);
        Assert.Equal("Accepted", accepted.Value!.Status);
        Assert.Equal(ServiceErrorKind.Conflict, (await requests.DeclineAsync(TutorUserId, created.Value.Id)).Error);

        var tutors = await requests.GetMyTutorsAsync(PupilUserId);
        Assert.Single(tutors.Value!);
        Assert.Equal(tutor.Id, tutors.Value![0].TutorId);
        Assert.Equal(conversationId, tutors.Value![0].ConversationId);

        var students = await requests.GetMyStudentsAsync(TutorUserId);
        Assert.Single(students.Value!);
        Assert.Equal(pupil.Id, students.Value![0].PupilId);

        var whileActive = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "More", "A1"));
        Assert.Equal(ServiceErrorKind.Conflict, whileActive.Error);

        var ended = await requests.EndTutoringAsync(PupilUserId, tutor.Id, "Стало неудобно");
        Assert.True(ended.IsSuccess);
        Assert.Empty((await requests.GetMyTutorsAsync(PupilUserId)).Value!);

        var reapplied = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Back again", "A1"));
        Assert.True(reapplied.IsSuccess);
        Assert.Equal(conversationId, reapplied.Value!.ConversationId);
    }

    [Fact]
    public async Task End_tutoring_deactivates_link_removes_group_memberships_and_posts_reason()
    {
        var (db, tutor, pupil, _) = await CreateAsync(available: true);
        await using var _db = db;
        var requests = new StudentRequestRepository(db);
        var groups = new GroupRepository(db);

        var created = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Exam", "A1"));
        await requests.AcceptAsync(TutorUserId, created.Value!.Id);

        var group = await groups.CreateAsync(TutorUserId, new CreateGroupRequest("Evening"));
        var added = await groups.AddMemberAsync(TutorUserId, group.Value!.Id, new AddGroupMemberRequest(pupil.Id));
        Assert.True(added.IsSuccess);

        var ended = await requests.EndTutoringAsync(PupilUserId, tutor.Id, "Переезд");
        Assert.True(ended.IsSuccess);

        var link = await db.TutorStudentLinks.SingleAsync(l => l.TutorId == tutor.Id && l.PupilId == pupil.Id);
        Assert.False(link.IsActive);
        Assert.NotNull(link.EndedAt);
        Assert.Empty(await db.GroupMembers.ToListAsync());
        var message = await db.Messages.SingleAsync();
        Assert.Contains("Переезд", message.Body);

        var reAdd = await groups.AddMemberAsync(TutorUserId, group.Value.Id, new AddGroupMemberRequest(pupil.Id));
        Assert.Equal(ServiceErrorKind.Conflict, reAdd.Error);
    }

    [Fact]
    public async Task Individual_assignment_requires_active_student_and_owned_exercise()
    {
        var (db, tutor, pupil, _) = await CreateAsync(available: true);
        await using var _db = db;
        var requests = new StudentRequestRepository(db);
        var assignments = new TutorAssignmentRepository(db);

        var exercise = new ExerciseEntity
        {
            TutorId = tutor.Id, Type = "Vocabulary", SchemaVersion = 1,
            Title = "Words", CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        var inactive = await assignments.CreateIndividualAsync(TutorUserId, new CreateIndividualAssignmentRequest(
            pupil.Id, exercise.Id));
        Assert.Equal(ServiceErrorKind.Conflict, inactive.Error);

        var created = await requests.CreateAsync(PupilUserId, new CreateStudentRequestRequest(
            tutor.Id, "Exam", "A1"));
        await requests.AcceptAsync(TutorUserId, created.Value!.Id);

        var active = await assignments.CreateIndividualAsync(TutorUserId, new CreateIndividualAssignmentRequest(
            pupil.Id, exercise.Id));
        Assert.True(active.IsSuccess);
        Assert.Equal(pupil.Id, active.Value!.PupilId);
        Assert.Null(active.Value.GroupId);

        await requests.EndTutoringAsync(PupilUserId, tutor.Id, "Переезд");
        var afterEnd = await assignments.CreateIndividualAsync(TutorUserId, new CreateIndividualAssignmentRequest(
            pupil.Id, exercise.Id));
        Assert.Equal(ServiceErrorKind.Conflict, afterEnd.Error);
    }

    [Fact]
    public async Task Individual_assignment_allows_public_exercise_for_foreign_tutor_but_not_private()
    {
        var (db, tutor, pupil, _) = await CreateAsync();
        await using var _db = db;
        _db.Tutors.Add(new TutorEntity { Name = "Boris", Subject = "Math", UserId = 30 });
        await _db.SaveChangesAsync();
        var foreignTutor = await _db.Tutors.SingleAsync(t => t.UserId == 30);

        _db.TutorStudentLinks.Add(new TutorStudentLinkEntity
        {
            TutorId = foreignTutor.Id,
            PupilId = pupil.Id,
            IsActive = true,
            StartedAt = DateTime.UtcNow
        });
        var publicExercise = new ExerciseEntity
        {
            TutorId = tutor.Id, Type = "Vocabulary", SchemaVersion = 1, Title = "Public",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow, IsPublic = true
        };
        var privateExercise = new ExerciseEntity
        {
            TutorId = tutor.Id, Type = "Vocabulary", SchemaVersion = 1, Title = "Private",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow
        };
        var archivedPublic = new ExerciseEntity
        {
            TutorId = tutor.Id, Type = "Vocabulary", SchemaVersion = 1, Title = "Archived",
            CreatedAt = DateTime.UtcNow, UpdatedAt = DateTime.UtcNow, IsPublic = true, IsArchived = true
        };
        db.Exercises.AddRange(publicExercise, privateExercise, archivedPublic);
        await db.SaveChangesAsync();

        var assignments = new TutorAssignmentRepository(db);

        var allowed = await assignments.CreateIndividualAsync(30,
            new CreateIndividualAssignmentRequest(pupil.Id, publicExercise.Id));
        var deniedPrivate = await assignments.CreateIndividualAsync(30,
            new CreateIndividualAssignmentRequest(pupil.Id, privateExercise.Id));
        var deniedArchived = await assignments.CreateIndividualAsync(30,
            new CreateIndividualAssignmentRequest(pupil.Id, archivedPublic.Id));

        Assert.True(allowed.IsSuccess);
        Assert.Equal(foreignTutor.Id, allowed.Value!.TutorId);
        Assert.Equal(pupil.Id, allowed.Value.PupilId);
        Assert.Equal(ServiceErrorKind.NotFound, deniedPrivate.Error);
        Assert.Equal(ServiceErrorKind.NotFound, deniedArchived.Error);
    }
}

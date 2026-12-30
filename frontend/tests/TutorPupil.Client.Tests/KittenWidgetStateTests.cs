using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Client.Tests;

public class KittenWidgetStateTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Widget_is_happy_without_login_or_pupil_role(bool signedIn, bool pupil)
    {
        var state = PupilAssignmentProgress.GetWidgetState(
            signedIn,
            pupil,
            null,
            AssignmentKittenMood.Sleeping,
            "7");

        Assert.Equal(AssignmentKittenMood.Happy, state.Mood);
        Assert.Equal("0", state.Badge);
    }

    [Fact]
    public void Widget_uses_assignments_when_loaded()
    {
        var assignments = new List<PupilAssignmentListItemDto>
        {
            Assignment(1, null, 3),
            Assignment(2, 1, 3)
        };

        var state = PupilAssignmentProgress.GetWidgetState(
            true,
            true,
            assignments,
            AssignmentKittenMood.Happy,
            "0");

        Assert.Equal(AssignmentKittenMood.Thoughtful, state.Mood);
        Assert.Equal("1", state.Badge);
    }

    [Fact]
    public void Widget_is_happy_after_any_submitted_attempt()
    {
        var assignments = new List<PupilAssignmentListItemDto>
        {
            Assignment(1, 1, 3),
            Assignment(2, 0, 2)
        };

        var state = PupilAssignmentProgress.GetWidgetState(true, true, assignments);

        Assert.Equal(AssignmentKittenMood.Happy, state.Mood);
        Assert.Equal("0", state.Badge);
    }

    [Fact]
    public void Widget_keeps_previous_state_on_load_error()
    {
        var state = PupilAssignmentProgress.GetWidgetState(
            true,
            true,
            null,
            AssignmentKittenMood.Thoughtful,
            "4");

        Assert.Equal(AssignmentKittenMood.Thoughtful, state.Mood);
        Assert.Equal("4", state.Badge);
    }

    [Fact]
    public void Widget_sleeps_when_signed_in_without_cached_state()
    {
        var state = PupilAssignmentProgress.GetWidgetState(true, true, null);

        Assert.Equal(AssignmentKittenMood.Sleeping, state.Mood);
        Assert.Equal("…", state.Badge);
    }

    private static PupilAssignmentListItemDto Assignment(int id, int? bestScore, int maxScore) =>
        new(
            AssignmentId: id,
            ExerciseId: id,
            ExerciseTitle: $"Exercise {id}",
            ExerciseType: "Vocabulary",
            SchemaVersion: 1,
            AssignedAt: DateTime.UtcNow,
            DueAt: null,
            IsLocked: false,
            AttemptCount: bestScore.HasValue ? 1 : 0,
            BestScore: bestScore,
            MaxScore: maxScore,
            LastSubmittedAt: bestScore.HasValue ? DateTime.UtcNow : null,
            IsSelfAssigned: false);
}

using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Localization;

namespace TutorPupil.Client.Services;

public enum AssignmentKittenMood
{
    Sleeping,
    Thoughtful,
    Happy
}

/// <summary>Готовое состояние виджета котёнка для Web и MAUI.</summary>
public sealed record AssignmentKittenState(
    AssignmentKittenMood Mood,
    int? UnfinishedCount,
    string Text,
    string AriaLabel,
    string Badge);

/// <summary>Общее правило подсчёта незавершённых заданий преподавателя.</summary>
public static class PupilAssignmentProgress
{
    public static bool IsComplete(PupilAssignmentListItemDto assignment) =>
        assignment.BestScore.HasValue && assignment.BestScore.Value == assignment.MaxScore;

    public static int CountUnfinished(IEnumerable<PupilAssignmentListItemDto> assignments) =>
        assignments.Count(a => !a.IsSelfAssigned && !IsComplete(a));

    public static AssignmentKittenState GetState(IReadOnlyList<PupilAssignmentListItemDto>? assignments)
    {
        if (assignments is null)
        {
            return new AssignmentKittenState(
                AssignmentKittenMood.Sleeping,
                null,
                I18n.T("kitten.title"),
                I18n.T("kitten.aria.sleeping"),
                "…");
        }

        var count = CountUnfinished(assignments);
        if (count > 0)
        {
            return new AssignmentKittenState(
                AssignmentKittenMood.Thoughtful,
                count,
                I18n.Plural(
                    count,
                    "kitten.unfinished.one",
                    "kitten.unfinished.few",
                    "kitten.unfinished.many",
                    "kitten.unfinished.other"),
                I18n.Format("kitten.aria.thoughtful", count),
                count.ToString());
        }

        return new AssignmentKittenState(
            AssignmentKittenMood.Happy,
            0,
            I18n.T("kitten.done"),
            I18n.T("kitten.aria.happy"),
            "0");
    }
}

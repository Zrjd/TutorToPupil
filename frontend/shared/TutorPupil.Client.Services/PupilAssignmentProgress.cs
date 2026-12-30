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
        assignment.BestScore.HasValue;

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

    /// <summary>
    /// Правило виджета на домашнем экране: без входа или вне роли ученика котёнок радуется,
    /// при ошибке загрузки остаётся последнее удачное состояние, без кэша он спит.
    /// </summary>
    public static AssignmentKittenState GetWidgetState(
        bool isSignedIn,
        bool isPupil,
        IReadOnlyList<PupilAssignmentListItemDto>? assignments,
        AssignmentKittenMood? previousMood = null,
        string? previousBadge = null)
    {
        if (!isSignedIn || !isPupil)
        {
            return GetState(Array.Empty<PupilAssignmentListItemDto>());
        }

        if (assignments is not null)
        {
            return GetState(assignments);
        }

        if (previousMood.HasValue)
        {
            return new AssignmentKittenState(
                previousMood.Value,
                null,
                string.Empty,
                string.Empty,
                previousBadge ?? string.Empty);
        }

        return GetState(null);
    }
}

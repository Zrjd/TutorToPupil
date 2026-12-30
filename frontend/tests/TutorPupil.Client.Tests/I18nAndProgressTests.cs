using System.Globalization;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Localization;
using TutorPupil.Client.Services;

namespace TutorPupil.Client.Tests;

public class I18nTests : IDisposable
{
    public I18nTests() => I18n.SetLanguage("en");

    public void Dispose() => I18n.SetLanguage("en");

    [Theory]
    [InlineData("ru-RU", "ru")]
    [InlineData("RU", "ru")]
    [InlineData("en-US", "en")]
    [InlineData("de-DE", "en")]
    [InlineData("", "en")]
    [InlineData(null, "en")]
    public void Normalize_returns_supported_primary_language_or_english(string? code, string expected) =>
        Assert.Equal(expected, I18n.Normalize(code));

    [Theory]
    [InlineData("ru-RU,ru;q=0.9,en;q=0.5", "ru")]
    [InlineData("de-DE,fr;q=0.8,ru;q=0.2", "ru")]
    [InlineData("fr-FR,de;q=0.8", "en")]
    [InlineData("", "en")]
    public void DetectFromLocale_picks_first_supported_locale(string locale, string expected) =>
        Assert.Equal(expected, I18n.DetectFromLocale(locale));

    [Fact]
    public void SetLanguage_switches_catalog_and_culture()
    {
        I18n.SetLanguage("ru");
        Assert.Equal("ru", I18n.CurrentLanguage);
        Assert.Equal("ru", I18n.CurrentCulture.TwoLetterISOLanguageName);
        Assert.Equal("Задания: …", I18n.T("kitten.title"));
        Assert.Equal("Мои учителя", I18n.T("Мои учителя"));

        I18n.SetLanguage("en-US");
        Assert.Equal("en", I18n.CurrentLanguage);
        Assert.Equal("Assignments: …", I18n.T("kitten.title"));
        Assert.Equal("My teachers", I18n.T("Мои учителя"));
        Assert.Equal("en", I18n.Normalize("de-DE"));
    }

    [Fact]
    public void Format_uses_selected_culture_and_arguments()
    {
        I18n.SetLanguage("ru");
        Assert.Equal("Котёнок задумался: осталось сдать 3", I18n.Format("kitten.aria.thoughtful", 3));
        Assert.Equal(new DateTime(2026, 12, 27, 14, 5, 0).ToString("g", CultureInfo.GetCultureInfo("ru")),
            string.Format(I18n.CurrentCulture, "{0:g}", new DateTime(2026, 12, 27, 14, 5, 0)));
    }

    [Theory]
    [InlineData("ru", 1, "1 задание ждёт сдачи")]
    [InlineData("ru", 2, "2 задания ждут сдачи")]
    [InlineData("ru", 5, "5 заданий ждут сдачи")]
    [InlineData("ru", 11, "11 заданий ждут сдачи")]
    [InlineData("ru", 21, "21 задание ждёт сдачи")]
    [InlineData("en", 1, "1 assignment awaits submission")]
    [InlineData("en", 3, "3 assignments await submission")]
    public void Plural_uses_language_rules(string language, int count, string expected)
    {
        I18n.SetLanguage(language);

        var actual = I18n.Plural(
            count,
            "kitten.unfinished.one",
            "kitten.unfinished.few",
            "kitten.unfinished.many",
            "kitten.unfinished.other");

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void AssignmentProgress_counts_only_unfinished_teacher_assignments()
    {
        I18n.SetLanguage("ru");
        var assignments = new List<PupilAssignmentListItemDto>
        {
            Assignment(1, bestScore: null, maxScore: 3, selfAssigned: false),
            Assignment(2, bestScore: 1, maxScore: 3, selfAssigned: false),
            Assignment(3, bestScore: 3, maxScore: 3, selfAssigned: false),
            Assignment(4, bestScore: 3, maxScore: 3, selfAssigned: false),
            Assignment(5, bestScore: null, maxScore: 3, selfAssigned: true),
            Assignment(6, bestScore: 1, maxScore: 3, selfAssigned: true)
        };

        var state = PupilAssignmentProgress.GetState(assignments);

        Assert.Equal(AssignmentKittenMood.Thoughtful, state.Mood);
        Assert.Equal(1, state.UnfinishedCount);
        Assert.Equal("1 задание ждёт сдачи", state.Text);
        Assert.Equal("1", state.Badge);
        Assert.Equal("Котёнок задумался: осталось сдать 1", state.AriaLabel);
        Assert.Equal(1, PupilAssignmentProgress.CountUnfinished(assignments));
    }

    [Fact]
    public void AssignmentProgress_is_happy_when_no_teacher_assignments_remain()
    {
        I18n.SetLanguage("en");
        var assignments = new List<PupilAssignmentListItemDto>
        {
            Assignment(1, bestScore: 3, maxScore: 3, selfAssigned: false),
            Assignment(2, bestScore: null, maxScore: 3, selfAssigned: true)
        };

        var state = PupilAssignmentProgress.GetState(assignments);

        Assert.Equal(AssignmentKittenMood.Happy, state.Mood);
        Assert.Equal(0, state.UnfinishedCount);
        Assert.Equal("0 assignments — all submitted", state.Text);
        Assert.Equal("0", state.Badge);
        Assert.Equal("Kitten is happy: all assignments are submitted", state.AriaLabel);
    }

    [Fact]
    public void AssignmentProgress_is_sleeping_while_count_is_unknown()
    {
        I18n.SetLanguage("en");

        var state = PupilAssignmentProgress.GetState(null);

        Assert.Equal(AssignmentKittenMood.Sleeping, state.Mood);
        Assert.Null(state.UnfinishedCount);
        Assert.Equal("Assignments: …", state.Text);
        Assert.Equal("…", state.Badge);
        Assert.Equal("Kitten is sleeping: assignment count is loading", state.AriaLabel);
    }

    [Theory]
    [InlineData(null, 3, false)]
    [InlineData(0, 3, true)]
    [InlineData(2, 3, true)]
    [InlineData(3, 3, true)]
    public void IsComplete_requires_submitted_attempt(int? bestScore, int maxScore, bool expected)
    {
        var assignment = Assignment(1, bestScore, maxScore, selfAssigned: false);

        Assert.Equal(expected, PupilAssignmentProgress.IsComplete(assignment));
    }

    [Fact]
    public void State_text_follows_current_language()
    {
        var assignments = new List<PupilAssignmentListItemDto>
        {
            Assignment(1, null, 3, selfAssigned: false)
        };

        I18n.SetLanguage("ru");
        Assert.Equal("1 задание ждёт сдачи", PupilAssignmentProgress.GetState(assignments).Text);

        I18n.SetLanguage("en");
        Assert.Equal("1 assignment awaits submission", PupilAssignmentProgress.GetState(assignments).Text);
    }

    private static PupilAssignmentListItemDto Assignment(
        int id, int? bestScore, int maxScore, bool selfAssigned) =>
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
            IsSelfAssigned: selfAssigned);
}

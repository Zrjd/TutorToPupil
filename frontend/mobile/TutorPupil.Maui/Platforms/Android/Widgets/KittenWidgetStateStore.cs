using Microsoft.Maui.Storage;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Widgets;

/// <summary>Последнее удачное состояние виджета и снимок сессии для мгновенного показа.</summary>
internal static class KittenWidgetStateStore
{
    public const string AuthSignedOut = "";
    public const string AuthPupil = "Pupil";
    public const string AuthOther = "Other";

    private const string MoodKey = "kitten_widget.cached_mood";
    private const string BadgeKey = "kitten_widget.cached_badge";
    private const string LastMoodKey = "kitten_widget.last_mood";
    private const string LastBadgeKey = "kitten_widget.last_badge";
    private const string AuthKey = "kitten_widget.auth";

    public static (AssignmentKittenMood? Mood, string Badge) ReadCached()
    {
        var moodText = Preferences.Default.Get(MoodKey, string.Empty);
        if (!Enum.TryParse<AssignmentKittenMood>(moodText, out var mood))
        {
            return (null, "…");
        }

        return (mood, Preferences.Default.Get(BadgeKey, "…"));
    }

    public static void SaveCached(AssignmentKittenState state)
    {
        Preferences.Default.Set(MoodKey, state.Mood.ToString());
        Preferences.Default.Set(BadgeKey, state.Badge);
    }

    public static void ClearCache()
    {
        Preferences.Default.Remove(MoodKey);
        Preferences.Default.Remove(BadgeKey);
    }

    public static (AssignmentKittenMood? Mood, string Badge) ReadLastDisplayed()
    {
        var moodText = Preferences.Default.Get(LastMoodKey, string.Empty);
        if (!Enum.TryParse<AssignmentKittenMood>(moodText, out var mood))
        {
            return (null, "…");
        }

        return (mood, Preferences.Default.Get(LastBadgeKey, "…"));
    }

    public static void SaveLastDisplayed(AssignmentKittenState state)
    {
        Preferences.Default.Set(LastMoodKey, state.Mood.ToString());
        Preferences.Default.Set(LastBadgeKey, state.Badge);
    }

    public static string ReadAuth() => Preferences.Default.Get(AuthKey, AuthSignedOut);

    public static string AuthValue(bool signedIn, bool isPupil) =>
        !signedIn ? AuthSignedOut : isPupil ? AuthPupil : AuthOther;

    public static void SaveAuth(bool signedIn, bool isPupil) =>
        Preferences.Default.Set(AuthKey, AuthValue(signedIn, isPupil));

    /// <summary>Синхронное состояние для первого кадра без ожидания фоновой загрузки.</summary>
    public static AssignmentKittenState ResolveInitialState()
    {
        if (ReadAuth() != AuthPupil)
        {
            return PupilAssignmentProgress.GetWidgetState(isSignedIn: false, isPupil: false, assignments: null);
        }

        var (mood, badge) = ReadCached();
        if (mood.HasValue)
        {
            return new AssignmentKittenState(mood.Value, null, string.Empty, string.Empty, badge);
        }

        return PupilAssignmentProgress.GetWidgetState(isSignedIn: true, isPupil: true, assignments: null);
    }
}

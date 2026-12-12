using Microsoft.Maui.Storage;
using TutorPupil.Maui.Resources.Themes;

namespace TutorPupil.Maui.Services;

public enum AppMood
{
    Tutor,
    Pupil
}

public enum AppVariant
{
    Light,
    Dark
}

/// <summary>
/// Swaps the theme resource dictionaries at runtime. Two moods (strict tutor,
/// warm pupil) and two variants (light, dark) combine into four palettes.
/// </summary>
public static class ThemeManager
{
    private const string MoodKey = "theme.mood";
    private const string VariantKey = "theme.variant";
    private const string ManualKey = "theme.manual";

    public static AppMood Mood { get; private set; } = AppMood.Pupil;
    public static AppVariant Variant { get; private set; } = AppVariant.Light;

    /// <summary>True when the user picked a theme explicitly in the profile.</summary>
    public static bool IsManual { get; private set; }

    public static event EventHandler? Changed;

    /// <summary>Applies the saved theme, or the default from the system theme.</summary>
    public static void Initialize()
    {
        var mood = ReadEnum(MoodKey, AppMood.Pupil);
        var variant = Preferences.Default.ContainsKey(VariantKey)
            ? ReadEnum(VariantKey, AppVariant.Light)
            : SystemVariant();
        var manual = Preferences.Default.Get(ManualKey, false);

        Apply(mood, variant, manual);
    }

    /// <summary>Applies the mood that matches the signed-in role unless the user chose a theme.</summary>
    public static bool ApplyRoleDefault(string? role)
    {
        if (IsManual)
        {
            return false;
        }

        var mood = string.Equals(role, "Tutor", StringComparison.OrdinalIgnoreCase)
            ? AppMood.Tutor
            : AppMood.Pupil;

        if (mood == Mood)
        {
            return false;
        }

        Apply(mood, Variant, false);
        return true;
    }

    public static void Apply(AppMood mood, AppVariant variant, bool manual)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        Mood = mood;
        Variant = variant;
        IsManual = manual;

        var merged = app.Resources.MergedDictionaries;
        var stale = merged.OfType<IThemeResourceDictionary>().Cast<ResourceDictionary>().ToList();
        foreach (var dictionary in stale)
        {
            merged.Remove(dictionary);
        }

        merged.Add(CreatePalette(mood, variant));
        merged.Add(CreateStyles(mood));

        Preferences.Default.Set(MoodKey, mood.ToString());
        Preferences.Default.Set(VariantKey, variant.ToString());
        Preferences.Default.Set(ManualKey, manual);

        RefreshSystemBars();

        Changed?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>Matches the Android status and navigation bars to the palette.</summary>
    public static void RefreshSystemBars()
    {
#if ANDROID
        var window = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity?.Window;
        if (window is null || Application.Current is null)
        {
            return;
        }

        if (Application.Current.Resources.TryGetValue("ShellBackgroundColor", out var value) &&
            value is Color background)
        {
            var color = Android.Graphics.Color.Argb(
                255,
                (int)Math.Round(background.Red * 255),
                (int)Math.Round(background.Green * 255),
                (int)Math.Round(background.Blue * 255));
            window.SetStatusBarColor(color);
            window.SetNavigationBarColor(color);
        }

        var controller = AndroidX.Core.View.WindowCompat.GetInsetsController(window, window.DecorView);
        var lightIcons = Variant == AppVariant.Light;
        controller.AppearanceLightStatusBars = lightIcons;
        controller.AppearanceLightNavigationBars = lightIcons;
#endif
    }

    /// <summary>
    /// Rebuilds the shell so pages that already resolved theme keys pick up the
    /// new palette, then returns to the given route.
    /// </summary>
    public static async Task ReloadShellAsync(string? route)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        var shell = new AppShell();
        app.MainPage = shell;

        if (!string.IsNullOrWhiteSpace(route))
        {
            await shell.GoToAsync(route);
        }
    }

    private static ResourceDictionary CreatePalette(AppMood mood, AppVariant variant) =>
        (mood, variant) switch
        {
            (AppMood.Tutor, AppVariant.Light) => new TutorLight(),
            (AppMood.Tutor, AppVariant.Dark) => new TutorDark(),
            (AppMood.Pupil, AppVariant.Dark) => new PupilDark(),
            _ => new PupilLight()
        };

    private static ResourceDictionary CreateStyles(AppMood mood) =>
        mood == AppMood.Tutor ? new TutorStyles() : new PupilStyles();

    private static AppVariant SystemVariant() =>
        Application.Current?.RequestedTheme == AppTheme.Dark ? AppVariant.Dark : AppVariant.Light;

    private static TEnum ReadEnum<TEnum>(string key, TEnum fallback) where TEnum : struct, Enum =>
        Enum.TryParse<TEnum>(Preferences.Default.Get(key, string.Empty), out var value) ? value : fallback;
}

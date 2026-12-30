using Microsoft.Maui.Storage;

namespace TutorPupil.Maui.Services;

/// <summary>Настройки виджета котёнка, общие для интерфейса приложения и фонового обновления.</summary>
public static class KittenWidgetSettings
{
    public const int MinPeriodMinutes = 15;
    public const int DefaultPeriodMinutes = 15;
    public const int MaxPeriodMinutes = 1440;

    private const string PeriodKey = "kitten_widget.period_minutes";
    private const string AnimateKey = "kitten_widget.animate";

    public static int PeriodMinutes
    {
        get => Math.Clamp(Preferences.Default.Get(PeriodKey, DefaultPeriodMinutes), MinPeriodMinutes, MaxPeriodMinutes);
        set => Preferences.Default.Set(PeriodKey, Math.Clamp(value, MinPeriodMinutes, MaxPeriodMinutes));
    }

    public static bool AnimateOnRefresh
    {
        get => Preferences.Default.Get(AnimateKey, true);
        set => Preferences.Default.Set(AnimateKey, value);
    }
}

using Android.Content;

namespace TutorPupil.Maui.Widgets;

/// <summary>Общие действия провайдеров виджетов котёнка.</summary>
internal static class KittenWidgetProviderActions
{
    public static void OnEnabled(Context? context)
    {
        if (context is not null)
        {
            ScheduleForPupil(context);
        }
    }

    public static void OnUpdate(Context? context)
    {
        if (context is null)
        {
            return;
        }

        KittenWidgetRenderer.UpdateAllWidgets(context, KittenWidgetStateStore.ResolveInitialState(), animate: false);
        ScheduleForPupil(context);
    }

    private static void ScheduleForPupil(Context context)
    {
        if (KittenWidgetStateStore.ReadAuth() != KittenWidgetStateStore.AuthPupil)
        {
            return;
        }

        KittenWidgetScheduler.SchedulePeriodic(context);
        KittenWidgetScheduler.EnqueueImmediate(context);
    }
}

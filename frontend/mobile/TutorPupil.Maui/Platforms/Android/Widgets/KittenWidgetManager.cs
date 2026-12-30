using Android.Appwidget;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Widgets;

/// <summary>Публичные действия с виджетом для интерфейса приложения.</summary>
public static class KittenWidgetManager
{
    public static void ApplySettings()
    {
        var context = Android.App.Application.Context;
        if (KittenWidgetStateStore.ReadAuth() != KittenWidgetStateStore.AuthPupil)
        {
            return;
        }

        KittenWidgetScheduler.SchedulePeriodic(context);
        KittenWidgetRenderer.UpdateAllWidgets(context, KittenWidgetStateStore.ResolveInitialState(), animate: false);
        KittenWidgetScheduler.EnqueueImmediate(context);
    }

    /// <summary>Синхронизирует снимок сессии и виджет после входа, восстановления или выхода.</summary>
    public static void SyncSession(bool signedIn, string? role)
    {
        var context = Android.App.Application.Context;
        var isPupil = signedIn && string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase);
        KittenWidgetStateStore.SaveAuth(signedIn, isPupil);

        if (!isPupil)
        {
            KittenWidgetStateStore.ClearCache();
            KittenWidgetScheduler.Cancel(context);
            var happy = PupilAssignmentProgress.GetWidgetState(
                isSignedIn: false,
                isPupil: false,
                assignments: null);
            KittenWidgetRenderer.UpdateAllWidgets(context, happy, animate: false);
            return;
        }

        var cached = KittenWidgetStateStore.ReadCached();
        var state = PupilAssignmentProgress.GetWidgetState(
            isSignedIn: true,
            isPupil: true,
            assignments: null,
            cached.Mood,
            cached.Badge);
        KittenWidgetRenderer.UpdateAllWidgets(context, state, animate: false);

        // Background refresh drives both the widget and the launcher icon, even without a widget.
        KittenWidgetScheduler.SchedulePeriodic(context);
        KittenWidgetScheduler.EnqueueImmediate(context);
    }

    public static void NotifySignedOut() => SyncSession(signedIn: false, role: null);

    public static bool RequestPinWidget()
    {
        var activity = Microsoft.Maui.ApplicationModel.Platform.CurrentActivity;
        if (activity is null || !OperatingSystem.IsAndroidVersionAtLeast(26))
        {
            return false;
        }

        var manager = AppWidgetManager.GetInstance(activity);
        if (manager is null)
        {
            return false;
        }

        var component = KittenWidgetRenderer.GetComponentName(activity);
        return manager.RequestPinAppWidget(component, null, null);
    }
}

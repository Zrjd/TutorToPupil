using Android.Content;
using AndroidX.Work;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.Widgets;

/// <summary>Периодическое и немедленное фоновое обновление виджета через WorkManager.</summary>
internal static class KittenWidgetScheduler
{
    private const string PeriodicWorkName = "kitten_widget_periodic";
    private const string ImmediateWorkName = "kitten_widget_immediate";

    public static void SchedulePeriodic(Context context)
    {
        var minutes = Math.Clamp(
            KittenWidgetSettings.PeriodMinutes,
            KittenWidgetSettings.MinPeriodMinutes,
            KittenWidgetSettings.MaxPeriodMinutes);
        var request = new PeriodicWorkRequest.Builder(
            typeof(KittenWidgetWorker),
            TimeSpan.FromMinutes(minutes)).Build();

        WorkManager.GetInstance(context).EnqueueUniquePeriodicWork(
            PeriodicWorkName,
            ExistingPeriodicWorkPolicy.Update!,
            request);
    }

    public static void EnqueueImmediate(Context context)
    {
        var request = new OneTimeWorkRequest.Builder(typeof(KittenWidgetWorker)).Build();
        WorkManager.GetInstance(context).EnqueueUniqueWork(
            ImmediateWorkName,
            ExistingWorkPolicy.Replace!,
            request);
    }

    public static void Cancel(Context context)
    {
        var manager = WorkManager.GetInstance(context);
        manager.CancelUniqueWork(PeriodicWorkName);
        manager.CancelUniqueWork(ImmediateWorkName);
    }
}

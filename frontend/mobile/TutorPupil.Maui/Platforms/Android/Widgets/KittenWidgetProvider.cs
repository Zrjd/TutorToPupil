using Android.App;
using Android.Appwidget;
using Android.Content;

namespace TutorPupil.Maui.Widgets;

/// <summary>Точка входа Android-виджета котёнка 2×1.</summary>
[BroadcastReceiver(Enabled = true, Exported = false, Label = "@string/kitten_widget_name")]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/kitten_widget_info")]
public sealed class KittenWidgetProvider : AppWidgetProvider
{
    public override void OnEnabled(Context? context)
    {
        base.OnEnabled(context);
        KittenWidgetProviderActions.OnEnabled(context);
    }

    public override void OnDisabled(Context? context)
    {
        base.OnDisabled(context);
        // The launcher icon keeps updating in the background even without widgets.
    }

    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        base.OnUpdate(context, appWidgetManager, appWidgetIds);
        KittenWidgetProviderActions.OnUpdate(context);
    }
}

using Android.App;
using Android.Appwidget;
using Android.Content;

namespace TutorPupil.Maui.Widgets;

/// <summary>Точка входа Android-виджета котёнка 2×2.</summary>
[BroadcastReceiver(Enabled = true, Exported = false, Label = "@string/kitten_widget_2x2_name")]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/kitten_widget_2x2_info")]
public sealed class KittenWidgetProvider2x2 : AppWidgetProvider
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

using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using Bitmap = Android.Graphics.Bitmap;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Graphics.Platform;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Drawing;

namespace TutorPupil.Maui.Widgets;

internal enum KittenWidgetKind
{
    Compact,
    Square,
    Wide
}

/// <summary>Рисует кадры котёнка через KittenDrawable и обновляет RemoteViews всех экземпляров.</summary>
internal static class KittenWidgetRenderer
{
    private const int CompactWidthDp = 54;
    private const int CompactHeightDp = 44;
    private const int SquareWidthDp = 84;
    private const int SquareHeightDp = 68;
    private const int WideWidthDp = 54;
    private const int WideHeightDp = 44;
    private const float DecoratedInsetDp = 1.5f;
    private const float OutlineRadiusDp = 1.1f;
    private const float ShadowOffsetYDp = 1.4f;
    private const float ShadowBlurDp = 1.4f;
    private const int OutlineSteps = 16;
    private const int AnimationFrames = 14;
    private const int FrameDelayMs = 80;

    private static readonly int OutlineColor = unchecked((int)0xFFA56A48);
    private static readonly int ShadowColor = unchecked((int)0x666B4636);

    private static readonly KittenWidgetKind[] AllKinds =
    {
        KittenWidgetKind.Compact,
        KittenWidgetKind.Square,
        KittenWidgetKind.Wide
    };

    public static ComponentName GetComponentName(Context context) =>
        GetComponentName(context, KittenWidgetKind.Compact);

    public static bool HasWidgets(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null)
        {
            return false;
        }

        foreach (var kind in AllKinds)
        {
            var ids = manager.GetAppWidgetIds(GetComponentName(context, kind));
            if (ids is not null && ids.Length > 0)
            {
                return true;
            }
        }

        return false;
    }

    public static void UpdateAllWidgets(Context context, AssignmentKittenState state, bool animate)
    {
        KittenWidgetStateStore.SaveLastDisplayed(state);
        KittenIconManager.Apply(context, state.Mood);

        var manager = AppWidgetManager.GetInstance(context);
        if (manager is null)
        {
            return;
        }

        var targets = new List<(KittenWidgetKind Kind, int[] Ids)>();
        foreach (var kind in AllKinds)
        {
            var ids = manager.GetAppWidgetIds(GetComponentName(context, kind));
            if (ids is not null && ids.Length > 0)
            {
                targets.Add((kind, ids));
            }
        }

        if (targets.Count == 0)
        {
            return;
        }

        var pendingIntent = CreateLaunchPendingIntent(context);
        if (animate)
        {
            var phaseSpan = GetAnimationPhaseSpan(state.Mood);
            for (var frame = 0; frame < AnimationFrames; frame++)
            {
                var phase = phaseSpan * frame / (AnimationFrames - 1);
                foreach (var target in targets)
                {
                    var frameViews = BuildViews(context, target.Kind, state, phase, pendingIntent);
                    foreach (var id in target.Ids)
                    {
                        manager.UpdateAppWidget(id, frameViews);
                    }
                }

                if (frame < AnimationFrames - 1)
                {
                    Thread.Sleep(FrameDelayMs);
                }
            }
        }

        foreach (var target in targets)
        {
            var finalViews = BuildViews(context, target.Kind, state, 0f, pendingIntent);
            foreach (var id in target.Ids)
            {
                manager.UpdateAppWidget(id, finalViews);
            }
        }
    }

    private static ComponentName GetComponentName(Context context, KittenWidgetKind kind)
    {
        var providerType = kind switch
        {
            KittenWidgetKind.Compact => typeof(KittenWidgetProvider),
            KittenWidgetKind.Square => typeof(KittenWidgetProvider2x2),
            _ => typeof(KittenWidgetProvider4x1)
        };

        return new ComponentName(context, Java.Lang.Class.FromType(providerType));
    }

    private static float GetAnimationPhaseSpan(AssignmentKittenMood mood) => mood switch
    {
        AssignmentKittenMood.Sleeping => MathF.Tau / 0.55f,
        AssignmentKittenMood.Thoughtful => MathF.Tau / 0.6f,
        _ => MathF.Tau / 0.9f
    };

    private static RemoteViews BuildViews(
        Context context,
        KittenWidgetKind kind,
        AssignmentKittenState state,
        float phase,
        PendingIntent pendingIntent)
    {
        return kind switch
        {
            KittenWidgetKind.Compact => BuildCompactViews(context, state, phase, pendingIntent),
            KittenWidgetKind.Square => BuildSquareViews(context, state, phase, pendingIntent),
            _ => BuildWideViews(context, state, phase, pendingIntent)
        };
    }

    private static RemoteViews BuildCompactViews(
        Context context,
        AssignmentKittenState state,
        float phase,
        PendingIntent pendingIntent)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.kitten_widget);
        var bitmap = RenderKitten(context, state.Mood, phase, CompactWidthDp, CompactHeightDp);
        views.SetImageViewBitmap(Resource.Id.kitten_widget_image, bitmap);
        views.SetTextViewText(Resource.Id.kitten_widget_badge, state.Badge);

        SetClicks(
            views,
            pendingIntent,
            Resource.Id.kitten_widget_root,
            Resource.Id.kitten_widget_content,
            Resource.Id.kitten_widget_image,
            Resource.Id.kitten_widget_badge);
        return views;
    }

    private static RemoteViews BuildSquareViews(
        Context context,
        AssignmentKittenState state,
        float phase,
        PendingIntent pendingIntent)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.kitten_widget_2x2);
        var bitmap = RenderKitten(
            context,
            state.Mood,
            phase,
            SquareWidthDp,
            SquareHeightDp,
            withOutline: true);
        views.SetImageViewBitmap(Resource.Id.kitten_widget_2x2_image, bitmap);
        views.SetTextViewText(Resource.Id.kitten_widget_2x2_badge, state.Badge);
        views.SetTextViewText(
            Resource.Id.kitten_widget_2x2_label,
            GetShortLabel(context, state.Mood));

        SetClicks(
            views,
            pendingIntent,
            Resource.Id.kitten_widget_2x2_root,
            Resource.Id.kitten_widget_2x2_image,
            Resource.Id.kitten_widget_2x2_badge,
            Resource.Id.kitten_widget_2x2_label);
        return views;
    }

    private static RemoteViews BuildWideViews(
        Context context,
        AssignmentKittenState state,
        float phase,
        PendingIntent pendingIntent)
    {
        var views = new RemoteViews(context.PackageName, Resource.Layout.kitten_widget_4x1);
        var bitmap = RenderKitten(
            context,
            state.Mood,
            phase,
            WideWidthDp,
            WideHeightDp,
            withOutline: true);
        views.SetImageViewBitmap(Resource.Id.kitten_widget_4x1_image, bitmap);
        views.SetTextViewText(
            Resource.Id.kitten_widget_4x1_label,
            GetShortLabel(context, state.Mood));
        views.SetTextViewText(Resource.Id.kitten_widget_4x1_count, state.Badge);

        SetClicks(
            views,
            pendingIntent,
            Resource.Id.kitten_widget_4x1_root,
            Resource.Id.kitten_widget_4x1_image,
            Resource.Id.kitten_widget_4x1_label,
            Resource.Id.kitten_widget_4x1_count);
        return views;
    }

    private static void SetClicks(RemoteViews views, PendingIntent pendingIntent, params int[] viewIds)
    {
        foreach (var viewId in viewIds)
        {
            views.SetOnClickPendingIntent(viewId, pendingIntent);
        }
    }

    private static string GetShortLabel(Context context, AssignmentKittenMood mood)
    {
        var resourceId = mood switch
        {
            AssignmentKittenMood.Happy => Resource.String.kitten_widget_label_happy,
            AssignmentKittenMood.Sleeping => Resource.String.kitten_widget_label_sleeping,
            _ => Resource.String.kitten_widget_label_thoughtful
        };

        return context.GetString(resourceId) ?? string.Empty;
    }

    private static Bitmap RenderKitten(
        Context context,
        AssignmentKittenMood mood,
        float phase,
        int widthDp,
        int heightDp,
        bool withOutline = false)
    {
        var density = context.Resources?.DisplayMetrics?.Density ?? 1f;
        var width = Math.Max(1, (int)MathF.Round(widthDp * density));
        var height = Math.Max(1, (int)MathF.Round(heightDp * density));

        var export = new PlatformBitmapExportContext(
            width,
            height,
            displayScale: 1f,
            dpi: 96,
            disposeBitmap: false,
            transparent: true);
        try
        {
            var inset = withOutline ? DecoratedInsetDp * density : 0f;
            var drawBounds = new RectF(inset, inset, width - inset, height - inset);
            var drawable = new KittenDrawable { Mood = mood, Phase = phase };
            drawable.Draw(export.Canvas, drawBounds);

            var source = export.Bitmap;
            var metrics = context.Resources?.DisplayMetrics;
            if (!withOutline)
            {
                if (metrics is not null)
                {
                    source.Density = (int)metrics.DensityDpi;
                }

                return source;
            }

            return RenderWithOutline(source, density, width, height, metrics);
        }
        finally
        {
            export.Dispose();
        }
    }

    private static Bitmap RenderWithOutline(
        Bitmap source,
        float density,
        int width,
        int height,
        Android.Util.DisplayMetrics? metrics)
    {
        var densityDpi = 160;
        if (metrics is not null)
        {
            densityDpi = (int)metrics.DensityDpi;
        }

        source.Density = densityDpi;

        var result = Bitmap.CreateBitmap(width, height, Bitmap.Config.Argb8888!)!;
        result.Density = densityDpi;
        var canvas = new Android.Graphics.Canvas(result);

        using (var shadowFilter = new Android.Graphics.PorterDuffColorFilter(
                   new Android.Graphics.Color(ShadowColor),
                   Android.Graphics.PorterDuff.Mode.SrcIn))
        using (var shadowBlur = new Android.Graphics.BlurMaskFilter(
                   ShadowBlurDp * density,
                   Android.Graphics.BlurMaskFilter.Blur.Normal))
        using (var shadowPaint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias))
        {
            shadowPaint.SetColorFilter(shadowFilter);
            shadowPaint.SetMaskFilter(shadowBlur);
            canvas.DrawBitmap(source, 0f, ShadowOffsetYDp * density, shadowPaint);
        }

        using (var outlineFilter = new Android.Graphics.PorterDuffColorFilter(
                   new Android.Graphics.Color(OutlineColor),
                   Android.Graphics.PorterDuff.Mode.SrcIn))
        using (var outlinePaint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias))
        {
            outlinePaint.SetColorFilter(outlineFilter);
            var radius = OutlineRadiusDp * density;
            for (var step = 0; step < OutlineSteps; step++)
            {
                var angle = MathF.Tau * step / OutlineSteps;
                var dx = MathF.Cos(angle) * radius;
                var dy = MathF.Sin(angle) * radius;
                canvas.DrawBitmap(source, dx, dy, outlinePaint);
            }
        }

        using (var kittenPaint = new Android.Graphics.Paint(Android.Graphics.PaintFlags.AntiAlias))
        {
            canvas.DrawBitmap(source, 0f, 0f, kittenPaint);
        }

        return result;
    }

    private static PendingIntent CreateLaunchPendingIntent(Context context)
    {
        var intent = new Intent(context, typeof(MainActivity));
        intent.SetAction(MainActivity.OpenAssignmentsAction);
        intent.PutExtra(MainActivity.OpenAssignmentsExtra, true);
        intent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);

        var flags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(23))
        {
            flags |= PendingIntentFlags.Immutable;
        }

        return PendingIntent.GetActivity(
            context,
            0,
            intent,
            flags)!;
    }
}

using Android.Content;
using Android.Content.PM;
using Android.Util;
using Microsoft.Maui.Storage;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Widgets;

/// <summary>Переключает activity-alias лаунчера под настроение котёнка.</summary>
internal static class KittenIconManager
{
    private const string LogTag = nameof(KittenIconManager);
    private const string AliasStorageKey = "kitten_icon.launcher_alias";

    private static readonly string[] Aliases =
    {
        "LauncherHappy",
        "LauncherThoughtful",
        "LauncherSleeping"
    };

    private static readonly object Gate = new();

    public static void Apply(Context context, AssignmentKittenMood mood)
    {
        var package = context.PackageName;
        var manager = context.PackageManager;
        if (string.IsNullOrWhiteSpace(package) || manager is null)
        {
            return;
        }

        var target = AliasClassName(mood);
        lock (Gate)
        {
            try
            {
                if (IsOnlyEnabled(manager, package, target))
                {
                    Preferences.Default.Set(AliasStorageKey, target);
                    return;
                }

                // Disable the previous launcher entry first, then enable the new one.
                foreach (var alias in Aliases)
                {
                    if (string.Equals(alias, target, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    var component = new ComponentName(package, $"{package}.{alias}");
                    if (IsEffectivelyEnabled(manager, component, alias))
                    {
                        manager.SetComponentEnabledSetting(
                            component,
                            ComponentEnabledState.Disabled,
                            ComponentEnableOption.DontKillApp);
                    }
                }

                var targetComponent = new ComponentName(package, $"{package}.{target}");
                if (!IsEffectivelyEnabled(manager, targetComponent, target))
                {
                    manager.SetComponentEnabledSetting(
                        targetComponent,
                        ComponentEnabledState.Enabled,
                        ComponentEnableOption.DontKillApp);
                }

                Preferences.Default.Set(AliasStorageKey, target);
            }
            catch (Exception ex)
            {
                Log.Warn(LogTag, $"Launcher icon switch failed: {ex.Message}");
            }
        }
    }

    private static bool IsOnlyEnabled(PackageManager manager, string package, string target)
    {
        foreach (var alias in Aliases)
        {
            var component = new ComponentName(package, $"{package}.{alias}");
            var expected = string.Equals(alias, target, StringComparison.Ordinal);
            if (IsEffectivelyEnabled(manager, component, alias) != expected)
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsEffectivelyEnabled(PackageManager manager, ComponentName component, string alias)
    {
        var state = manager.GetComponentEnabledSetting(component);
        if (state == ComponentEnabledState.Enabled)
        {
            return true;
        }

        if (state == ComponentEnabledState.Disabled)
        {
            return false;
        }

        // Manifest defaults: only the happy alias is enabled.
        return string.Equals(alias, "LauncherHappy", StringComparison.Ordinal);
    }

    private static string AliasClassName(AssignmentKittenMood mood) => mood switch
    {
        AssignmentKittenMood.Thoughtful => "LauncherThoughtful",
        AssignmentKittenMood.Sleeping => "LauncherSleeping",
        _ => "LauncherHappy"
    };
}

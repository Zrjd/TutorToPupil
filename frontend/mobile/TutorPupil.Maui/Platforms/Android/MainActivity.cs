using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace TutorPupil.Maui;

// AppCompat theme required by the Shell flyout's Material AppBarLayout.
[Activity(
    Name = "com.tutorpupil.maui.MainActivity",
    Theme = "@style/TutorPupilTheme",
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    public const string OpenAssignmentsAction = "tutorpupil.action.OPEN_ASSIGNMENTS";
    public const string OpenAssignmentsExtra = "open_assignments";

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        HandleIntent(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent is null)
        {
            return;
        }

        Intent = intent;
        HandleIntent(intent);
    }

    private static void HandleIntent(Intent? intent)
    {
        if (intent is null)
        {
            return;
        }

        if (intent.GetBooleanExtra(OpenAssignmentsExtra, false)
            || string.Equals(intent.Action, OpenAssignmentsAction, StringComparison.Ordinal))
        {
            App.OpenAssignmentsFromWidget();
        }
    }
}

using Android.App;
using Android.Content.PM;

namespace TutorPupil.Maui;

// AppCompat theme required by the Shell flyout's Material AppBarLayout.
[Activity(
    Theme = "@style/TutorPupilTheme",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.ScreenSize
        | ConfigChanges.Orientation
        | ConfigChanges.UiMode
        | ConfigChanges.ScreenLayout
        | ConfigChanges.SmallestScreenSize
        | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
}

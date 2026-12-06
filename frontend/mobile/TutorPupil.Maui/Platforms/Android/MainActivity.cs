using Android.App;
using Android.Content.PM;

namespace TutorPupil.Maui;

// No Theme attribute: Maui.MainTheme/Maui.SplashTheme resources are generated only from
// MauiIcon/MauiSplashScreen items, which are commented out in the csproj.
[Activity(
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

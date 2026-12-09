using System.Diagnostics;

namespace TutorPupil.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        var shell = new AppShell();
        MainPage = shell;

        // Restore the JWT from SecureStorage after the shell is visible.
        // Navigating before the window exists silently leaves the user on login.
        shell.Loaded += OnShellLoaded;
    }

    private async void OnShellLoaded(object? sender, EventArgs e)
    {
        if (sender is AppShell shell)
        {
            shell.Loaded -= OnShellLoaded;
        }

        await RestoreSessionAsync();
    }

    private static async Task RestoreSessionAsync()
    {
        try
        {
            var auth = MauiProgram.Services.GetRequiredService<TutorPupil.Client.Services.AuthService>();
            var token = await auth.GetStoredTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            auth.SetStoredToken(token);

            // The shell always starts on the login page; send a returning user
            // straight to the section that matches the stored role.
            var role = Services.JwtClaims.ReadRole(token);
            var home = string.Equals(role, "Tutor", StringComparison.OrdinalIgnoreCase)
                ? "//exercises"
                : "//assignments";

            await MainThread.InvokeOnMainThreadAsync(() => Shell.Current.GoToAsync(home));
        }
        catch (Exception ex)
        {
            // A broken token must never block application start, but record it.
            Debug.WriteLine($"Session restore failed: {ex}");
        }
    }
}

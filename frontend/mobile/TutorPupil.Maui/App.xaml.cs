namespace TutorPupil.Maui;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        MainPage = new AppShell();

        // Restore the JWT from SecureStorage after a restart,
        // otherwise every API call returns 401 until the next login.
        _ = RestoreSessionAsync();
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
        catch
        {
            // A broken token must never block application start.
        }
    }
}

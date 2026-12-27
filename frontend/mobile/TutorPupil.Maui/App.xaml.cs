using System.Diagnostics;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui;

public partial class App : global::Microsoft.Maui.Controls.Application
{
    public App()
    {
        InitializeComponent();

        // Android defaults to Pan, which slides the window instead of shrinking
        // it. Resize gives the page a real keyboard-free height, so ScrollView
        // content below the focused Entry stays reachable.
        this.On<global::Microsoft.Maui.Controls.PlatformConfiguration.Android>()
            .UseWindowSoftInputModeAdjust(WindowSoftInputModeAdjust.Resize);

        // Load the saved palette before any page is created, so every control
        // resolves the theme keys on first layout.
        ThemeManager.Initialize();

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

        ThemeManager.RefreshSystemBars();
        await RestoreSessionAsync();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = base.CreateWindow(activationState);
        window.Created += (_, _) => ThemeManager.RefreshSystemBars();
        return window;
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
            AppSession.Role = role;
            AppSession.UserId = Services.JwtClaims.ReadUserId(token);
            ThemeManager.ApplyRoleDefault(role);
            var home = role switch
            {
                "Tutor" => "//student-requests",
                "Pupil" => "//my-teachers",
                "Admin" => "//admin-resets",
                _ => null
            };

            if (home is not null)
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    if (Shell.Current is AppShell shell)
                    {
                        shell.ApplyRole(role);
                    }

                    return Shell.Current.GoToAsync(home);
                });
            }
        }
        catch (Exception ex)
        {
            // A broken token must never block application start, but record it.
            Debug.WriteLine($"Session restore failed: {ex}");
        }
    }
}

using System.Diagnostics;
using Microsoft.Maui.Controls.PlatformConfiguration;
using Microsoft.Maui.Controls.PlatformConfiguration.AndroidSpecific;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui;

public partial class App : global::Microsoft.Maui.Controls.Application
{
    private static bool _sessionRestored;
    private static string? _pendingRoute;

    /// <summary>Нажатие на виджет: после восстановления сессии открыть задания ученика.</summary>
    public static void OpenAssignmentsFromWidget()
    {
        _pendingRoute = "//assignments";
        MainThread.BeginInvokeOnMainThread(async () => await TryOpenPendingRouteAsync());
    }

    /// <summary>Открыть отложенный маршрут после входа или восстановления сессии.</summary>
    public static async Task TryOpenPendingRouteAsync()
    {
        if (!_sessionRestored || _pendingRoute is null || string.IsNullOrWhiteSpace(AppSession.Role))
        {
            return;
        }

        var route = _pendingRoute;
        _pendingRoute = null;
        if (!AppSession.IsRole("Pupil"))
        {
            return;
        }

        if (Shell.Current is null)
        {
            _pendingRoute = route;
            return;
        }

        try
        {
            await Shell.Current.GoToAsync(route);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Widget navigation failed: {ex}");
        }
    }

    public App()
    {
        // Load the interface language before any page resolves localized markup.
        LanguageManager.Initialize();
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
#if WINDOWS
        window.HandlerChanged += (_, _) =>
        {
            if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
            {
                KittenWindowIconManager.Attach(nativeWindow);
            }
        };
        if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window currentWindow)
        {
            KittenWindowIconManager.Attach(currentWindow);
        }
        window.Activated += (_, _) => _ = KittenStatusMonitor.RefreshAsync();
#endif
        return window;
    }

    private static async Task RestoreSessionAsync()
    {
        var signedIn = false;
        string? role = null;
        try
        {
            var auth = MauiProgram.Services.GetRequiredService<TutorPupil.Client.Services.AuthService>();
            var token = await auth.GetStoredTokenAsync();
            if (string.IsNullOrWhiteSpace(token))
            {
                return;
            }

            signedIn = true;
            auth.SetStoredToken(token);
            role = Services.JwtClaims.ReadRole(token);

            // Pull the profile language so a choice made on another device wins.
            var languageChanged = false;
            try
            {
                var me = await auth.GetMeAsync();
                if (me.IsSuccess && me.Value is not null)
                {
                    languageChanged = LanguageManager.ApplyFromProfile(me.Value.PreferredUiLanguage);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Profile language sync failed: {ex}");
            }

            // The shell always starts on the login page; send a returning user
            // straight to the section that matches the stored role.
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
                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    if (languageChanged)
                    {
                        await ThemeManager.ReloadShellAsync(home);
                        return;
                    }

                    if (Shell.Current is AppShell shell)
                    {
                        shell.ApplyRole(role);
                    }

                    await Shell.Current.GoToAsync(home);
                });
            }
        }
        catch (Exception ex)
        {
            // A broken token must never block application start, but record it.
            Debug.WriteLine($"Session restore failed: {ex}");
        }
        finally
        {
#if ANDROID
            TutorPupil.Maui.Widgets.KittenWidgetManager.SyncSession(signedIn, role);
#elif WINDOWS
            KittenStatusMonitor.SyncSession(signedIn, role);
#endif
            _sessionRestored = true;
            await TryOpenPendingRouteAsync();
        }
    }
}

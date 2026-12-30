using System.Diagnostics;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private readonly IServiceProvider _serviceProvider;
    private string _email = string.Empty;
    private string _password = string.Empty;

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Password
    {
        get => _password;
        set => SetProperty(ref _password, value);
    }

    public ICommand LoginCommand => new AsyncRelayCommand(LoginAsync);
    public ICommand NavigateToRegisterCommand => new Command(() => Shell.Current.GoToAsync("//register"));
    public ICommand ForgotPasswordCommand => new Command(() => Shell.Current.GoToAsync("forgot-password"));
    public ICommand SwitchLanguageCommand => new AsyncRelayCommand<string>(SwitchLanguageAsync);

    public string LoginButtonText => IsBusy ? I18n.T("Вход…") : I18n.T("Войти");

    public LoginViewModel(AuthService authService, IServiceProvider serviceProvider)
    {
        _authService = authService;
        _serviceProvider = serviceProvider;
        Title = I18n.T("Вход");

        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsBusy))
                OnPropertyChanged(nameof(LoginButtonText));
        };
    }

    private async Task LoginAsync()
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var result = await _authService.LoginAsync(new LoginRequest
            {
                Email = Email,
                Password = Password
            });

            if (result.IsSuccess)
            {
                try
                {
                    var me = await _authService.GetMeAsync();
                    if (me.IsSuccess && me.Value is not null)
                    {
                        LanguageManager.ApplyFromProfile(me.Value.PreferredUiLanguage);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Profile language sync failed: {ex}");
                }

                var token = result.Value?.Token;
                var role = JwtClaims.ReadRole(token);
                AppSession.Role = role;
                AppSession.UserId = JwtClaims.ReadUserId(token);
                ThemeManager.ApplyRoleDefault(role);
#if ANDROID
                TutorPupil.Maui.Widgets.KittenWidgetManager.SyncSession(signedIn: true, role);
#elif WINDOWS
                KittenStatusMonitor.SyncSession(signedIn: true, role);
#endif
                var home = role switch
                {
                    "Tutor" => "//student-requests",
                    "Pupil" => "//my-teachers",
                    "Admin" => "//admin-resets",
                    _ => "//assignments"
                };

                // Rebuild the shell so the restored page gets a normal navigation
                // bar and the latest palette. Logging in from a page that hides the
                // bar leaves the bar hidden on the next page otherwise.
                await ThemeManager.ReloadShellAsync(home);
                await App.TryOpenPendingRouteAsync();
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Ошибка входа");
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task SwitchLanguageAsync(string? code)
    {
        if (string.IsNullOrWhiteSpace(code) ||
            string.Equals(I18n.Normalize(code), I18n.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        LanguageManager.ApplyLocal(code);
        await ThemeManager.ReloadShellAsync("//login");
    }
}

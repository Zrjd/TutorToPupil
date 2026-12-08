using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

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

    public LoginViewModel(AuthService authService, IServiceProvider serviceProvider)
    {
        _authService = authService;
        _serviceProvider = serviceProvider;
        Title = "Вход";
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
                var role = JwtClaims.ReadRole(result.Value?.Token);
                var home = string.Equals(role, "Tutor", StringComparison.OrdinalIgnoreCase)
                    ? "//exercises"
                    : "//assignments";

                await Shell.Current.GoToAsync(home);
            }
            else
            {
                ErrorMessage = result.Detail ?? "Ошибка входа";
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
}

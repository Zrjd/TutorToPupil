using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class LoginViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private readonly IServiceProvider _serviceProvider;

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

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
                await Shell.Current.GoToAsync("//assignments");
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
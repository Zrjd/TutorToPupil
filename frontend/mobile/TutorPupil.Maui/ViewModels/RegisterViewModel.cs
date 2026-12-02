using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class RegisterViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = "Pupil";

    public List<string> Roles { get; } = new() { "Pupil", "Tutor" };

    public ICommand RegisterCommand => new AsyncRelayCommand(RegisterAsync);
    public ICommand NavigateToLoginCommand => new Command(() => Shell.Current.GoToAsync("//login"));

    public RegisterViewModel(AuthService authService)
    {
        _authService = authService;
        Title = "Регистрация";
    }

    private async Task RegisterAsync()
    {
        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var result = await _authService.RegisterAsync(new RegisterRequest
            {
                Email = Email,
                Password = Password,
                FullName = FullName,
                Role = Role
            });
            if (result.IsSuccess)
            {
                await Shell.Current.DisplayAlert("Успешно", result.Value?.Message ?? "Аккаунт создан", "ОК");
                await Shell.Current.GoToAsync("//login");
            }
            else
            {
                ErrorMessage = result.Detail ?? "Ошибка регистрации";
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
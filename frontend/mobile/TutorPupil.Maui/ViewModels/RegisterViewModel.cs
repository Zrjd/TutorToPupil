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

    public List<RoleOption> Roles { get; } = new()
    {
        new RoleOption("Pupil", "Ученик"),
        new RoleOption("Tutor", "Учитель")
    };

    public RoleOption SelectedRole { get; set; } = null!;

    public ICommand RegisterCommand => new AsyncRelayCommand(RegisterAsync);
    public ICommand NavigateToLoginCommand => new Command(() => Shell.Current.GoToAsync("//login"));

    public string RegisterButtonText => IsBusy ? "Создание…" : "Зарегистрироваться";

    public RegisterViewModel(AuthService authService)
    {
        _authService = authService;
        Title = "Регистрация";
        SelectedRole = Roles[0];

        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IsBusy))
                OnPropertyChanged(nameof(RegisterButtonText));
        };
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
                Role = SelectedRole?.Value ?? "Pupil"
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

/// <summary>Роль при регистрации: значение для API и подпись для интерфейса.</summary>
public sealed record RoleOption(string Value, string Display);
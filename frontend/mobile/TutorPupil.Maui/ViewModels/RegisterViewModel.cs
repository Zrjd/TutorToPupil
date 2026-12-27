using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class RegisterViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;

    public List<RoleOption> Roles { get; } = new()
    {
        new RoleOption("Pupil", I18n.T("Ученик")),
        new RoleOption("Tutor", I18n.T("Учитель"))
    };

    public RoleOption SelectedRole { get; set; } = null!;

    public ICommand RegisterCommand => new AsyncRelayCommand(RegisterAsync);
    public ICommand NavigateToLoginCommand => new Command(() => Shell.Current.GoToAsync("//login"));
    public ICommand SwitchLanguageCommand => new AsyncRelayCommand<string>(SwitchLanguageAsync);

    public string RegisterButtonText => IsBusy ? I18n.T("Создание…") : I18n.T("Зарегистрироваться");

    public RegisterViewModel(AuthService authService)
    {
        _authService = authService;
        Title = I18n.T("Регистрация");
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
                await Shell.Current.DisplayAlert(I18n.T("Успешно"), result.Value?.Message ?? I18n.T("Аккаунт создан"), I18n.T("ОК"));
                await Shell.Current.GoToAsync("//login");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Ошибка регистрации");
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
        await ThemeManager.ReloadShellAsync("//register");
    }
}

/// <summary>Роль при регистрации: значение для API и подпись для интерфейса.</summary>
public sealed record RoleOption(string Value, string Display);
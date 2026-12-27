using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ForgotPasswordViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private string _email = string.Empty;
    private string? _successMessage;
    private string? _devResetLink;

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public string? DevResetLink
    {
        get => _devResetLink;
        private set
        {
            if (SetProperty(ref _devResetLink, value))
            {
                OnPropertyChanged(nameof(HasDevResetLink));
            }
        }
    }

    public bool HasDevResetLink => !string.IsNullOrWhiteSpace(DevResetLink);

    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
    public ICommand OpenDevResetCommand => new AsyncRelayCommand(OpenDevResetAsync);
    public ICommand BackToLoginCommand => new Command(() => Shell.Current.GoToAsync("//login"));

    public ForgotPasswordViewModel(AuthService authService)
    {
        _authService = authService;
        Title = I18n.T("Восстановление пароля");
    }

    private async Task SubmitAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        DevResetLink = null;
        try
        {
            var result = await _authService.ForgotPasswordAsync(new ForgotPasswordRequest { Email = Email });
            if (result.IsSuccess && result.Value is not null)
            {
                SuccessMessage = result.Value.Message;
                DevResetLink = result.Value.DevResetLink;
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось отправить запрос."));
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

    private async Task OpenDevResetAsync()
    {
        if (string.IsNullOrWhiteSpace(DevResetLink)) return;

        var link = DevResetLink;
        var email = ExtractQuery(link, "email");
        var token = ExtractQuery(link, "token");
        await Shell.Current.GoToAsync(
            $"reset-password?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}");
    }

    private static string ExtractQuery(string link, string key)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)) return string.Empty;
        var query = uri.Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (string.Equals(Uri.UnescapeDataString(parts[0]), key, StringComparison.OrdinalIgnoreCase))
            {
                return parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
            }
        }

        return string.Empty;
    }
}

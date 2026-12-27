using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ResetPasswordViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private string _email = string.Empty;
    private string _token = string.Empty;
    private string _newPassword = string.Empty;
    private string _confirmPassword = string.Empty;
    private bool _success;

    public string Email
    {
        get => _email;
        set => SetProperty(ref _email, value);
    }

    public string Token
    {
        get => _token;
        set => SetProperty(ref _token, value);
    }

    public string NewPassword
    {
        get => _newPassword;
        set => SetProperty(ref _newPassword, value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetProperty(ref _confirmPassword, value);
    }

    public bool Success
    {
        get => _success;
        private set
        {
            if (SetProperty(ref _success, value))
            {
                OnPropertyChanged(nameof(IsFormVisible));
            }
        }
    }

    public bool IsFormVisible => !Success;

    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
    public ICommand BackToLoginCommand => new Command(() => Shell.Current.GoToAsync("//login"));

    public ResetPasswordViewModel(AuthService authService)
    {
        _authService = authService;
        Title = I18n.T("Новый пароль");
    }

    public void SetLink(string? email, string? token)
    {
        if (!string.IsNullOrWhiteSpace(email)) Email = email;
        if (!string.IsNullOrWhiteSpace(token)) Token = token;
    }

    private async Task SubmitAsync()
    {
        ErrorMessage = null;
        if (!string.Equals(NewPassword, ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = I18n.T("Пароли не совпадают.");
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _authService.ResetPasswordAsync(new ResetPasswordRequest
            {
                Email = Email.Trim(),
                Token = Token.Trim(),
                NewPassword = NewPassword
            });
            if (result.IsSuccess)
            {
                Success = true;
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось изменить пароль."));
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

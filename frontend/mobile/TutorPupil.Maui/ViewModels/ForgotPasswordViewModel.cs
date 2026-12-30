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

    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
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
        try
        {
            var result = await _authService.ForgotPasswordAsync(new ForgotPasswordRequest { Email = Email });
            if (result.IsSuccess && result.Value is not null)
            {
                SuccessMessage = result.Value.Message;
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

}

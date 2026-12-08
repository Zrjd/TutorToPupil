using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private string? _email;
    private string? _userName;
    private string? _role;

    public string? Email
    {
        get => _email;
        private set => SetProperty(ref _email, value);
    }

    public string? UserName
    {
        get => _userName;
        private set => SetProperty(ref _userName, value);
    }

    public string? Role
    {
        get => _role;
        private set
        {
            if (SetProperty(ref _role, value))
                OnPropertyChanged(nameof(RoleDisplayName));
        }
    }

    public string RoleDisplayName => Role switch
    {
        "Pupil" => "Ученик",
        "Tutor" => "Репетитор",
        _ => "Пользователь"
    };

    public ICommand LogoutCommand => new Command(Logout);
    public ICommand RefreshCommand => new AsyncRelayCommand(LoadProfileAsync);

    public ProfileViewModel(AuthService authService)
    {
        _authService = authService;
        Title = "Профиль";
    }

    private void Logout()
    {
        _authService.Logout();
        _ = Shell.Current.GoToAsync("//login");
    }

    public async Task LoadProfileAsync()
    {
        IsBusy = true;
        try
        {
            var token = await _authService.GetStoredTokenAsync();
            Email = JwtClaims.ReadEmail(token);
            UserName = JwtClaims.ReadName(token);
            Role = JwtClaims.ReadRole(token);
            Title = $"Профиль ({RoleDisplayName})";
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

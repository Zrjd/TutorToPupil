using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly AuthService _authService;

    public UserDto? User { get; private set; }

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
        Shell.Current.GoToAsync("//login");
    }

    public async Task LoadProfileAsync()
    {
        IsBusy = true;
        try
        {
            var token = _authService.GetStoredToken();
            // User info comes from JWT claims; for MVP we show stored info
            Title = $"Профиль ({RoleDisplayName})";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string RoleDisplayName => User?.Role switch
    {
        "Pupil" => "Ученик",
        "Tutor" => "Репетитор",
        _ => "Пользователь"
    };
}
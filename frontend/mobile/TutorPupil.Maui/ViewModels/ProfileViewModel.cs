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
    private bool _applyingTheme;
    private ThemeOption _selectedMood = null!;
    private ThemeOption _selectedVariant = null!;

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

    public List<ThemeOption> Moods { get; } = new()
    {
        new ThemeOption(nameof(AppMood.Tutor), "Строгое — для учителя"),
        new ThemeOption(nameof(AppMood.Pupil), "Тёплое — для ученика")
    };

    public List<ThemeOption> Variants { get; } = new()
    {
        new ThemeOption(nameof(AppVariant.Light), "Светлая"),
        new ThemeOption(nameof(AppVariant.Dark), "Тёмная")
    };

    public ThemeOption SelectedMood
    {
        get => _selectedMood;
        set
        {
            if (SetProperty(ref _selectedMood, value))
                ApplyTheme();
        }
    }

    public ThemeOption SelectedVariant
    {
        get => _selectedVariant;
        set
        {
            if (SetProperty(ref _selectedVariant, value))
                ApplyTheme();
        }
    }

    public string ThemeHint => ThemeManager.IsManual
        ? "Тема сохранится и при следующем входе."
        : "Тема подбирается по роли. Смена здесь закрепит её за вами.";

    public ICommand LogoutCommand => new Command(Logout);
    public ICommand RefreshCommand => new AsyncRelayCommand(LoadProfileAsync);

    public ProfileViewModel(AuthService authService)
    {
        _authService = authService;
        Title = "Профиль";

        _applyingTheme = true;
        _selectedMood = Moods.First(option => option.Value == ThemeManager.Mood.ToString());
        _selectedVariant = Variants.First(option => option.Value == ThemeManager.Variant.ToString());
        _applyingTheme = false;
    }

    private void ApplyTheme()
    {
        if (_applyingTheme)
        {
            return;
        }

        if (!Enum.TryParse<AppMood>(SelectedMood?.Value, out var mood) ||
            !Enum.TryParse<AppVariant>(SelectedVariant?.Value, out var variant))
        {
            return;
        }

        ThemeManager.Apply(mood, variant, manual: true);
        OnPropertyChanged(nameof(ThemeHint));

        // Already-created pages keep the palette they resolved at load time,
        // so rebuild the shell and land back on the profile.
        _ = ThemeManager.ReloadShellAsync("//profile");
    }

    private void Logout()
    {
        _authService.Logout();
        _ = ThemeManager.ReloadShellAsync("//login");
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

/// <summary>Вариант оформления: значение из ThemeManager и подпись для интерфейса.</summary>
public sealed record ThemeOption(string Value, string Display);

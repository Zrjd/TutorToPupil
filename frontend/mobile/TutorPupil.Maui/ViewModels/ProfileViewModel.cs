using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class ProfileViewModel : BaseViewModel
{
    private readonly AuthService _authService;
    private readonly ITutorProfileService _profileService;
    private string? _email;
    private string? _userName;
    private string? _role;
    private string? _successMessage;
    private bool _applyingTheme;
    private ThemeOption _selectedMood = null!;
    private ThemeOption _selectedVariant = null!;
    private TutorProfileDto? _tutorProfile;
    private string _tutorName = string.Empty;
    private string _tutorBio = string.Empty;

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
            {
                OnPropertyChanged(nameof(RoleDisplayName));
                OnPropertyChanged(nameof(IsTutor));
            }
        }
    }

    public bool IsTutor => string.Equals(Role, "Tutor", StringComparison.OrdinalIgnoreCase);

    public string RoleDisplayName => Role switch
    {
        "Pupil" => "Ученик",
        "Tutor" => "Репетитор",
        "Admin" => "Администратор",
        _ => "Пользователь"
    };

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public TutorProfileDto? TutorProfile
    {
        get => _tutorProfile;
        private set
        {
            if (SetProperty(ref _tutorProfile, value))
            {
                OnPropertyChanged(nameof(HasTutorProfile));
                OnPropertyChanged(nameof(AvailabilityText));
                OnPropertyChanged(nameof(AvailabilityButtonText));
            }
        }
    }

    public bool HasTutorProfile => TutorProfile is not null;
    public string AvailabilityText => TutorProfile?.IsAvailable == true
        ? "Показ ученикам: включён"
        : "Показ ученикам: выключен";
    public string AvailabilityButtonText => TutorProfile?.IsAvailable == true
        ? "Скрыть меня"
        : "Показать меня ученикам";

    public string TutorName
    {
        get => _tutorName;
        set => SetProperty(ref _tutorName, value);
    }

    public string TutorBio
    {
        get => _tutorBio;
        set => SetProperty(ref _tutorBio, value);
    }

    public ObservableCollection<LevelToggleItem> Levels { get; } = new();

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
    public ICommand SaveProfileCommand => new AsyncRelayCommand(SaveProfileAsync);
    public ICommand ToggleAvailabilityCommand => new AsyncRelayCommand(ToggleAvailabilityAsync);

    public ProfileViewModel(AuthService authService, ITutorProfileService profileService)
    {
        _authService = authService;
        _profileService = profileService;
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
        AppSession.Clear();
        _ = ThemeManager.ReloadShellAsync("//login");
    }

    public async Task LoadProfileAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var token = await _authService.GetStoredTokenAsync();
            Email = JwtClaims.ReadEmail(token);
            UserName = JwtClaims.ReadName(token);
            Role = JwtClaims.ReadRole(token);
            AppSession.Role = Role;
            AppSession.UserId = JwtClaims.ReadUserId(token);
            Title = $"Профиль ({RoleDisplayName})";

            if (IsTutor)
            {
                await LoadTutorProfileAsync();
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

    private async Task LoadTutorProfileAsync()
    {
        Levels.Clear();
        var levelsResult = await _profileService.GetLevelsAsync();
        var allLevels = levelsResult.IsSuccess && levelsResult.Value is not null
            ? levelsResult.Value
            : new List<LevelDto>();

        var profileResult = await _profileService.GetProfileAsync();
        if (!profileResult.IsSuccess || profileResult.Value is null)
        {
            ErrorMessage = profileResult.Detail ?? "Не удалось загрузить профиль репетитора.";
            return;
        }

        ApplyTutorProfile(profileResult.Value);

        var selected = profileResult.Value.Levels;
        foreach (var level in allLevels)
        {
            Levels.Add(new LevelToggleItem(level.Code, level.Label, selected.Contains(level.Code)));
        }
    }

    private void ApplyTutorProfile(TutorProfileDto profile)
    {
        TutorProfile = profile;
        TutorName = profile.Name;
        TutorBio = profile.Bio;
        UserName = profile.Name;
    }

    private async Task SaveProfileAsync()
    {
        if (!IsTutor) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var request = new UpdateTutorProfileRequest
            {
                Name = TutorName,
                Bio = TutorBio,
                Levels = Levels.Where(l => l.IsChecked).Select(l => l.Code).ToList()
            };
            var result = await _profileService.UpdateProfileAsync(request);
            if (result.IsSuccess && result.Value is not null)
            {
                ApplyTutorProfile(result.Value);
                SuccessMessage = "Профиль сохранён.";
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, "Не удалось сохранить профиль.");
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

    private async Task ToggleAvailabilityAsync()
    {
        if (TutorProfile is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _profileService.SetAvailabilityAsync(!TutorProfile.IsAvailable);
            if (result.IsSuccess && result.Value is not null)
            {
                ApplyTutorProfile(result.Value);
                SuccessMessage = TutorProfile.IsAvailable
                    ? "Показ ученикам включён."
                    : "Показ ученикам выключен.";
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, "Не удалось изменить доступность.");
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

/// <summary>Вариант оформления: значение из ThemeManager и подпись для интерфейса.</summary>
public sealed record ThemeOption(string Value, string Display);

/// <summary>Флажок уровня CEFR в профиле репетитора.</summary>
public sealed partial class LevelToggleItem : BaseViewModel
{
    private bool _isChecked;

    public LevelToggleItem(string code, string label, bool isChecked)
    {
        Code = code;
        Label = label;
        _isChecked = isChecked;
    }

    public string Code { get; }
    public string Label { get; }

    public bool IsChecked
    {
        get => _isChecked;
        set => SetProperty(ref _isChecked, value);
    }
}

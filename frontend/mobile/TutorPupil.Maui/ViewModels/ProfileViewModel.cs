using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;
#if ANDROID
using TutorPupil.Maui.Widgets;
#endif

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
    private bool _applyingLanguage;
    private ThemeOption _selectedMood = null!;
    private ThemeOption _selectedVariant = null!;
    private UiLanguageOption _selectedLanguage = null!;
    private TutorProfileDto? _tutorProfile;
    private string _tutorName = string.Empty;
    private string _tutorBio = string.Empty;
    private string? _widgetMessage;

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
        "Pupil" => I18n.T("Ученик"),
        "Tutor" => I18n.T("Репетитор"),
        "Admin" => I18n.T("Администратор"),
        _ => I18n.T("Пользователь")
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
        ? I18n.T("Показ ученикам: включён")
        : I18n.T("Показ ученикам: выключен");
    public string AvailabilityButtonText => TutorProfile?.IsAvailable == true
        ? I18n.T("Скрыть меня")
        : I18n.T("Показать меня ученикам");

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
        new ThemeOption(nameof(AppMood.Tutor), I18n.T("Строгое — для учителя")),
        new ThemeOption(nameof(AppMood.Pupil), I18n.T("Тёплое — для ученика"))
    };

    public List<ThemeOption> Variants { get; } = new()
    {
        new ThemeOption(nameof(AppVariant.Light), I18n.T("Светлая")),
        new ThemeOption(nameof(AppVariant.Dark), I18n.T("Тёмная"))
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

    public List<UiLanguageOption> UiLanguages { get; } = I18n.SupportedLanguages
        .Select(language => new UiLanguageOption(language.Code, language.NativeName))
        .ToList();

    public UiLanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (SetProperty(ref _selectedLanguage, value))
                ApplyLanguage();
        }
    }

    public string ThemeHint => ThemeManager.IsManual
        ? I18n.T("Тема сохранится и при следующем входе.")
        : I18n.T("Тема подбирается по роли. Смена здесь закрепит её за вами.");

    public bool IsWidgetSettingsVisible
    {
        get
        {
#if ANDROID
            return true;
#else
            return false;
#endif
        }
    }

    public double WidgetPeriodMinutes
    {
        get => KittenWidgetSettings.PeriodMinutes;
        set
        {
            var minutes = Math.Clamp(
                (int)Math.Round(value),
                KittenWidgetSettings.MinPeriodMinutes,
                KittenWidgetSettings.MaxPeriodMinutes);
            if (minutes == KittenWidgetSettings.PeriodMinutes)
            {
                return;
            }

            KittenWidgetSettings.PeriodMinutes = minutes;
            OnPropertyChanged(nameof(WidgetPeriodLabel));
            ApplyWidgetSettings();
        }
    }

    public string WidgetPeriodLabel =>
        I18n.Format("{0} мин", (int)KittenWidgetSettings.PeriodMinutes);

    public bool WidgetAnimate
    {
        get => KittenWidgetSettings.AnimateOnRefresh;
        set
        {
            if (KittenWidgetSettings.AnimateOnRefresh == value)
            {
                return;
            }

            KittenWidgetSettings.AnimateOnRefresh = value;
            ApplyWidgetSettings();
        }
    }

    public string? WidgetMessage
    {
        get => _widgetMessage;
        private set => SetProperty(ref _widgetMessage, value);
    }

    public ICommand LogoutCommand => new AsyncRelayCommand(LogoutAsync);
    public ICommand RefreshCommand => new AsyncRelayCommand(LoadProfileAsync);
    public ICommand SaveProfileCommand => new AsyncRelayCommand(SaveProfileAsync);
    public ICommand ToggleAvailabilityCommand => new AsyncRelayCommand(ToggleAvailabilityAsync);
    public ICommand AddWidgetCommand => new Command(AddWidget);

    public ProfileViewModel(AuthService authService, ITutorProfileService profileService)
    {
        _authService = authService;
        _profileService = profileService;
        Title = I18n.T("Профиль");

        _applyingTheme = true;
        _selectedMood = Moods.First(option => option.Value == ThemeManager.Mood.ToString());
        _selectedVariant = Variants.First(option => option.Value == ThemeManager.Variant.ToString());
        _applyingTheme = false;

        _applyingLanguage = true;
        _selectedLanguage = UiLanguages.FirstOrDefault(option => option.Code == I18n.CurrentLanguage)
            ?? UiLanguages[0];
        _applyingLanguage = false;
    }

    private void ApplyLanguage()
    {
        if (_applyingLanguage || SelectedLanguage is null ||
            string.Equals(SelectedLanguage.Code, I18n.CurrentLanguage, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        _ = ChangeLanguageAsync(SelectedLanguage);
    }

    private async Task ChangeLanguageAsync(UiLanguageOption option)
    {
        var changed = await LanguageManager.ChangeAsync(option.Code, syncProfile: true);
        if (!changed)
        {
            _applyingLanguage = true;
            SelectedLanguage = UiLanguages.First(o => o.Code == I18n.CurrentLanguage);
            _applyingLanguage = false;
            ErrorMessage = I18n.T("Не удалось сохранить язык интерфейса.");
            return;
        }

        // Static XAML labels resolve at page creation, so rebuild the shell in the new language.
        _ = ThemeManager.ReloadShellAsync("//profile");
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

    private async Task LogoutAsync()
    {
        await _authService.SetStoredTokenAsync(null);
        AppSession.Clear();
#if ANDROID
        KittenWidgetManager.NotifySignedOut();
#elif WINDOWS
        KittenStatusMonitor.SyncSession(signedIn: false, role: null);
#endif
        _ = ThemeManager.ReloadShellAsync("//login");
    }

    private void ApplyWidgetSettings()
    {
#if ANDROID
        KittenWidgetManager.ApplySettings();
#endif
    }

    private void AddWidget()
    {
#if ANDROID
        WidgetMessage = KittenWidgetManager.RequestPinWidget()
            ? I18n.T("Подтвердите добавление виджета на рабочем столе.")
            : I18n.T("Добавьте виджет вручную через меню рабочего стола.");
#else
        WidgetMessage = null;
#endif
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
            Title = I18n.Format("Профиль ({0})", RoleDisplayName);

            try
            {
                var me = await _authService.GetMeAsync();
                if (me.IsSuccess && me.Value is not null)
                {
                    if (LanguageManager.ApplyFromProfile(me.Value.PreferredUiLanguage))
                    {
                        _ = ThemeManager.ReloadShellAsync("//profile");
                        return;
                    }

                    if (string.IsNullOrWhiteSpace(me.Value.PreferredUiLanguage))
                    {
                        await _authService.UpdateLanguageAsync(I18n.CurrentLanguage);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Profile language sync failed: {ex.Message}");
            }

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
            ErrorMessage = profileResult.Detail ?? I18n.T("Не удалось загрузить профиль репетитора.");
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
                SuccessMessage = I18n.T("Профиль сохранён.");
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось сохранить профиль."));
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
                    ? I18n.T("Показ ученикам включён.")
                    : I18n.T("Показ ученикам выключен.");
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось изменить доступность."));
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

/// <summary>Язык интерфейса в выпадающем списке профиля.</summary>
public sealed record UiLanguageOption(string Code, string Display);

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

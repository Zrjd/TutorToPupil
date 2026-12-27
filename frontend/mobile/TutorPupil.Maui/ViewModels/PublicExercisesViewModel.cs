using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class PublicExercisesViewModel : BaseListViewModel<ExerciseDto>
{
    private readonly IExerciseService _exerciseService;
    private readonly IPupilExerciseService _pupilExerciseService;
    private readonly AuthService _authService;
    private bool _isPupil;
    private bool _isTutor;
    private string? _typeFilter;
    private string? _searchQuery;

    public ICommand LoadPublicExercisesCommand => new AsyncRelayCommand(LoadPublicExercisesAsync);
    public ICommand TakeExerciseCommand => new AsyncRelayCommand<ExerciseDto>(TakeExerciseAsync);
    public ICommand TestExerciseCommand => new AsyncRelayCommand<ExerciseDto>(TestExerciseAsync);
    public ICommand OpenMyStudentsCommand => new Command(() => Shell.Current.GoToAsync("//my-students"));

    public IReadOnlyList<string> TypeFilters { get; } = new[]
    {
        I18n.T("Все типы"), I18n.T("Словарь"), I18n.T("Пропуски"), I18n.T("Сборка предложения")
    };

    private string _selectedTypeFilter = I18n.T("Все типы");
    public string SelectedTypeFilter
    {
        get => _selectedTypeFilter;
        set
        {
            if (SetProperty(ref _selectedTypeFilter, value))
                _typeFilter = MapTypeFilter(value);
        }
    }

    public string? SearchQuery
    {
        get => _searchQuery;
        set => SetProperty(ref _searchQuery, value);
    }

    public bool IsPupil
    {
        get => _isPupil;
        private set => SetProperty(ref _isPupil, value);
    }

    public bool IsTutor
    {
        get => _isTutor;
        private set => SetProperty(ref _isTutor, value);
    }

    public string EmptyText => IsTutor
        ? I18n.T("Общедоступных упражнений нет")
        : I18n.T("Общедоступных упражнений пока нет.");

    public PublicExercisesViewModel(
        IExerciseService exerciseService,
        IPupilExerciseService pupilExerciseService,
        AuthService authService)
    {
        _exerciseService = exerciseService;
        _pupilExerciseService = pupilExerciseService;
        _authService = authService;
        Title = I18n.T("Каталог упражнений");
    }

    public async Task LoadPublicExercisesAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await EnsureRoleAsync();
            var result = await _exerciseService.GetPublicAsync(_typeFilter, SearchQuery);
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<ExerciseDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить каталог");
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

    private async Task EnsureRoleAsync()
    {
        var role = AppSession.Role;
        if (string.IsNullOrWhiteSpace(role))
        {
            var token = await _authService.GetStoredTokenAsync();
            role = JwtClaims.ReadRole(token);
            AppSession.Role = role;
            AppSession.UserId = JwtClaims.ReadUserId(token);
        }

        IsPupil = string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase);
        IsTutor = string.Equals(role, "Tutor", StringComparison.OrdinalIgnoreCase);
        OnPropertyChanged(nameof(EmptyText));
    }

    private static string? MapTypeFilter(string? label)
    {
        if (label == I18n.T("Словарь")) return "Vocabulary";
        if (label == I18n.T("Пропуски")) return "GapFill";
        if (label == I18n.T("Сборка предложения")) return "SentenceBuild";
        return null;
    }

    private async Task TestExerciseAsync(ExerciseDto? exercise)
    {
        if (exercise is null) return;
        await Shell.Current.GoToAsync($"testexercise?id={exercise.Id}");
    }

    private async Task TakeExerciseAsync(ExerciseDto? exercise)
    {
        if (exercise is null) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _pupilExerciseService.TakePublicAsync(exercise.Id);
            if (result.IsSuccess && result.Value is not null)
                await Shell.Current.GoToAsync($"assignmentdetail?id={result.Value.Id}");
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось взять упражнение");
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

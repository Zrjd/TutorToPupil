using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class PublicExercisesViewModel : BaseListViewModel<ExerciseDto>
{
    private readonly IExerciseService _exerciseService;
    private readonly IPupilExerciseService _pupilExerciseService;
    private readonly AuthService _authService;
    private bool _isPupil;

    public ICommand LoadPublicExercisesCommand => new AsyncRelayCommand(LoadPublicExercisesAsync);
    public ICommand TakeExerciseCommand => new AsyncRelayCommand<ExerciseDto>(TakeExerciseAsync);

    public bool IsPupil
    {
        get => _isPupil;
        private set => SetProperty(ref _isPupil, value);
    }

    public PublicExercisesViewModel(
        IExerciseService exerciseService,
        IPupilExerciseService pupilExerciseService,
        AuthService authService)
    {
        _exerciseService = exerciseService;
        _pupilExerciseService = pupilExerciseService;
        _authService = authService;
        Title = "Каталог упражнений";
    }

    public async Task LoadPublicExercisesAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            IsPupil = string.Equals(
                JwtClaims.ReadRole(_authService.GetStoredToken()),
                "Pupil",
                StringComparison.OrdinalIgnoreCase);

            var result = await _exerciseService.GetPublicAsync();
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<ExerciseDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? "Не удалось загрузить каталог";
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
                ErrorMessage = result.Detail ?? "Не удалось взять упражнение";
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

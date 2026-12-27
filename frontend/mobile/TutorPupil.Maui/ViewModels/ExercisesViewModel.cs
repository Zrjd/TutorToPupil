using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ExercisesViewModel : BaseListViewModel<ExerciseDto>
{
    private readonly IExerciseService _exerciseService;

    public ICommand LoadExercisesCommand => new AsyncRelayCommand(LoadExercisesAsync);
    public ICommand OpenExerciseCommand => new AsyncRelayCommand<ExerciseDto>(OpenExerciseAsync);
    public ICommand CreateVocabularyCommand => new AsyncRelayCommand(() => CreateExercise("Vocabulary"));
    public ICommand CreateGapFillCommand => new AsyncRelayCommand(() => CreateExercise("GapFill"));
    public ICommand CreateSentenceBuildCommand => new AsyncRelayCommand(() => CreateExercise("SentenceBuild"));

    public string FilterType { get; set; } = string.Empty;
    public bool IncludeArchived { get; set; }

    public ExercisesViewModel(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = I18n.T("Мои упражнения");
    }

    public async Task LoadExercisesAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetMineAsync(
                string.IsNullOrWhiteSpace(FilterType) ? null : FilterType,
                IncludeArchived);
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<ExerciseDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить упражнения");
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

    private async Task OpenExerciseAsync(ExerciseDto? exercise)
    {
        if (exercise is null) return;
        await Shell.Current.GoToAsync($"exercisedetail?id={exercise.Id}");
    }

    private async Task CreateExercise(string type)
    {
        await Shell.Current.GoToAsync($"createexercise?type={type}");
    }
}
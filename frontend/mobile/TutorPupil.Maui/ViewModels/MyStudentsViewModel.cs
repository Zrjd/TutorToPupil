using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class MyStudentsViewModel : BaseListViewModel<ActiveStudentDto>
{
    private readonly IStudentRequestService _requestService;
    private readonly IExerciseService _exerciseService;
    private readonly ITutorAssignmentService _assignmentService;
    private bool _denied;
    private string? _successMessage;
    private ActiveStudentOption? _selectedPupil;
    private AssignmentExerciseOption? _selectedExercise;

    public bool Denied
    {
        get => _denied;
        private set => SetProperty(ref _denied, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public ObservableCollection<ActiveStudentOption> StudentOptions { get; } = new();
    public ObservableCollection<AssignmentExerciseOption> ExerciseOptions { get; } = new();

    public ActiveStudentOption? SelectedPupil
    {
        get => _selectedPupil;
        set => SetProperty(ref _selectedPupil, value);
    }

    public AssignmentExerciseOption? SelectedExercise
    {
        get => _selectedExercise;
        set => SetProperty(ref _selectedExercise, value);
    }

    public bool IsEmpty => Items.Count == 0;
    public bool HasExercises => ExerciseOptions.Count > 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand AssignCommand => new AsyncRelayCommand(AssignAsync);
    public ICommand OpenChatCommand => new AsyncRelayCommand<int>(OpenChatAsync);

    public MyStudentsViewModel(
        IStudentRequestService requestService,
        IExerciseService exerciseService,
        ITutorAssignmentService assignmentService)
    {
        _requestService = requestService;
        _exerciseService = exerciseService;
        _assignmentService = assignmentService;
        Title = I18n.T("Мои ученики");
    }

    public async Task LoadAsync()
    {
        Denied = !AppSession.IsRole("Tutor");
        if (Denied)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var studentsResult = await _requestService.GetMyStudentsAsync();
            if (studentsResult.IsSuccess && studentsResult.Value is not null)
            {
                Items = new ObservableCollection<ActiveStudentDto>(studentsResult.Value);
                StudentOptions.Clear();
                foreach (var student in studentsResult.Value)
                    StudentOptions.Add(new ActiveStudentOption(student.PupilId, student.Name));
                SelectedPupil = null;
                OnPropertyChanged(nameof(IsEmpty));
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(studentsResult, I18n.T("Не удалось загрузить учеников."));
            }

            ExerciseOptions.Clear();
            var mine = await _exerciseService.GetMineAsync();
            if (mine.IsSuccess && mine.Value is not null)
            {
                foreach (var exercise in mine.Value)
                    ExerciseOptions.Add(new AssignmentExerciseOption(exercise.Id, exercise.Title));
            }
            else if (mine.Detail is not null && ErrorMessage is null)
            {
                ErrorMessage = ResultFormatting.Format(mine, I18n.T("Не удалось загрузить упражнения."));
            }

            var publicExercises = await _exerciseService.GetPublicAsync();
            if (publicExercises.IsSuccess && publicExercises.Value is not null)
            {
                foreach (var exercise in publicExercises.Value)
                    ExerciseOptions.Add(new AssignmentExerciseOption(exercise.Id, I18n.Format("Общедоступное: {0}", exercise.Title)));
            }

            SelectedExercise = null;
            OnPropertyChanged(nameof(HasExercises));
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

    private async Task AssignAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        if (SelectedPupil is null || SelectedExercise is null)
        {
            ErrorMessage = I18n.T("Выберите ученика и упражнение.");
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _assignmentService.CreateIndividualAsync(new CreateIndividualAssignmentRequest
            {
                PupilId = SelectedPupil.PupilId,
                ExerciseId = SelectedExercise.ExerciseId
            });
            if (result.IsSuccess)
            {
                SuccessMessage = I18n.T("Задание выдано.");
                SelectedExercise = null;
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось выдать задание."));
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

    private async Task OpenChatAsync(int conversationId)
    {
        if (conversationId <= 0) return;
        await Shell.Current.GoToAsync($"conversation?conversationId={conversationId}");
    }
}

public sealed record ActiveStudentOption(int PupilId, string Name);
public sealed record AssignmentExerciseOption(int ExerciseId, string Display);

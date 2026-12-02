using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class AssignmentsViewModel : BaseListViewModel<PupilAssignmentListItemDto>
{
    private readonly IPupilExerciseService _exerciseService;

    public ICommand LoadAssignmentsCommand => new AsyncRelayCommand(LoadAssignmentsAsync);
    public ICommand OpenAssignmentCommand<PupilAssignmentListItemDto>(PupilAssignmentListItemDto item) =>
        new Command(async () => await OpenAssignmentAsync(item));

    public AssignmentsViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "Мои задания";
    }

    public async Task LoadAssignmentsAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetAssignmentsAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<PupilAssignmentListItemDto>(result.Value);
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить задания";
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

    private async Task OpenAssignmentAsync(PupilAssignmentListItemDto assignment)
    {
        if (assignment is null) return;
        var navParams = new Dictionary<string, object>
        {
            { "assignmentId", assignment.AssignmentId },
            { "exerciseId", assignment.ExerciseId },
            { "exerciseTitle", assignment.ExerciseTitle },
            { "exerciseType", assignment.ExerciseType }
        };
        await Shell.Current.GoToAsync("//assignmentdetail", navParams);
    }
}
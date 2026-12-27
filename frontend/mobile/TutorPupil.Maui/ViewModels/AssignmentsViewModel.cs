using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class AssignmentsViewModel : BaseListViewModel<PupilAssignmentListItemDto>
{
    private readonly IPupilExerciseService _exerciseService;

    public ICommand LoadAssignmentsCommand => new AsyncRelayCommand(LoadAssignmentsAsync);
    public ICommand OpenAssignmentCommand =>
        new AsyncRelayCommand<PupilAssignmentListItemDto>(OpenAssignmentAsync);
    public ICommand OpenHistoryCommand =>
        new AsyncRelayCommand<PupilAssignmentListItemDto>(OpenHistoryAsync);

    public AssignmentsViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = I18n.T("Мои задания");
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
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить задания");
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

    private async Task OpenAssignmentAsync(PupilAssignmentListItemDto? assignment)
    {
        if (assignment is null) return;
        await Shell.Current.GoToAsync($"assignmentdetail?id={assignment.AssignmentId}");
    }

    private async Task OpenHistoryAsync(PupilAssignmentListItemDto? assignment)
    {
        if (assignment is null) return;
        await Shell.Current.GoToAsync($"submissions?assignmentId={assignment.AssignmentId}");
    }
}

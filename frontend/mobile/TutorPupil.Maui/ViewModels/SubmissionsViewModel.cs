using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class SubmissionsViewModel : BaseListViewModel<SubmissionResultDto>
{
    private readonly IPupilExerciseService _exerciseService;
    private int _assignmentId;

    public ICommand LoadSubmissionsCommand => new AsyncRelayCommand(LoadSubmissionsAsync);

    public SubmissionsViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "История попыток";
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadSubmissionsAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetSubmissionsAsync(_assignmentId);
            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<SubmissionResultDto>(result.Value);
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить попытки";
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
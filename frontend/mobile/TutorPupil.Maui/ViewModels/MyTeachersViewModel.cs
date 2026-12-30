using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class MyTeachersViewModel : BaseListViewModel<ActiveTutorDto>
{
    private readonly IStudentRequestService _requestService;
    private readonly IPupilExerciseService _exerciseService;
    private bool _denied;
    private ActiveTutorDto? _endingTutor;
    private string _endReason = string.Empty;
    private string _tutorName = string.Empty;
    private AssignmentKittenState _assignmentState = PupilAssignmentProgress.GetState(null);

    public ObservableCollection<StudentRequestDto> Requests { get; } = new();

    public AssignmentKittenState AssignmentState
    {
        get => _assignmentState;
        private set
        {
            if (SetProperty(ref _assignmentState, value))
            {
                OnPropertyChanged(nameof(AssignmentMood));
                OnPropertyChanged(nameof(AssignmentBadge));
                OnPropertyChanged(nameof(AssignmentAria));
            }
        }
    }

    public AssignmentKittenMood AssignmentMood => AssignmentState.Mood;
    public string AssignmentBadge => AssignmentState.Badge;
    public string AssignmentAria => AssignmentState.AriaLabel;

    public bool Denied
    {
        get => _denied;
        private set => SetProperty(ref _denied, value);
    }

    public ActiveTutorDto? EndingTutor
    {
        get => _endingTutor;
        private set
        {
            if (SetProperty(ref _endingTutor, value))
            {
                OnPropertyChanged(nameof(HasEndingTutor));
                OnPropertyChanged(nameof(HasNoEndingTutor));
            }
        }
    }

    public string EndReason
    {
        get => _endReason;
        set => SetProperty(ref _endReason, value);
    }

    public string TutorName
    {
        get => _tutorName;
        private set => SetProperty(ref _tutorName, value);
    }

    public bool HasEndingTutor => EndingTutor is not null;
    public bool HasNoEndingTutor => EndingTutor is null;
    public bool IsEmpty => Items.Count == 0;
    public bool HasNoRequests => Requests.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand OpenChatCommand => new AsyncRelayCommand<int>(OpenChatAsync);
    public ICommand StartEndingCommand => new RelayCommand<ActiveTutorDto>(StartEnding);
    public ICommand CancelEndingCommand => new Command(CancelEnding);
    public ICommand ConfirmEndCommand => new AsyncRelayCommand(ConfirmEndAsync);
    public ICommand ChooseTutorCommand => new Command(() => Shell.Current.GoToAsync("//choose-tutor"));
    public ICommand OpenInviteCommand => new Command(() => Shell.Current.GoToAsync("invite"));
    public ICommand OpenAssignmentsCommand => new AsyncRelayCommand(OpenAssignmentsAsync);

    public MyTeachersViewModel(IStudentRequestService requestService, IPupilExerciseService exerciseService)
    {
        _requestService = requestService;
        _exerciseService = exerciseService;
        Title = I18n.T("Мои учителя");
    }

    public async Task LoadAsync()
    {
        Denied = !AppSession.IsRole("Pupil");
        if (Denied)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        AssignmentState = PupilAssignmentProgress.GetState(null);
        try
        {
            var tutors = await _requestService.GetMyTutorsAsync();
            if (tutors.IsSuccess && tutors.Value is not null)
            {
                Items = new ObservableCollection<ActiveTutorDto>(tutors.Value);
                OnPropertyChanged(nameof(IsEmpty));
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(tutors, I18n.T("Не удалось загрузить репетиторов."));
            }

            var requests = await _requestService.GetPupilRequestsAsync();
            if (requests.IsSuccess && requests.Value is not null)
            {
                Requests.Clear();
                foreach (var request in requests.Value)
                    Requests.Add(request);
                OnPropertyChanged(nameof(HasNoRequests));
            }

            try
            {
                var assignments = await _exerciseService.GetAssignmentsAsync();
                AssignmentState = assignments.IsSuccess && assignments.Value is not null
                    ? PupilAssignmentProgress.GetState(assignments.Value)
                    : PupilAssignmentProgress.GetState(null);
#if WINDOWS
                if (assignments.IsSuccess && assignments.Value is not null)
                {
                    KittenStatusMonitor.ReportAssignments(assignments.Value);
                }
#endif
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Assignment kitten load failed: {ex.Message}");
                AssignmentState = PupilAssignmentProgress.GetState(null);
            }

            if (EndingTutor is not null)
            {
                EndingTutor = null;
                EndReason = string.Empty;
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

    private void StartEnding(ActiveTutorDto? tutor)
    {
        if (tutor is null) return;
        EndingTutor = tutor;
        TutorName = tutor.Name;
        EndReason = string.Empty;
        ErrorMessage = null;
    }

    private void CancelEnding()
    {
        EndingTutor = null;
        TutorName = string.Empty;
        EndReason = string.Empty;
    }

    private async Task ConfirmEndAsync()
    {
        if (EndingTutor is null) return;
        if (string.IsNullOrWhiteSpace(EndReason))
        {
            ErrorMessage = I18n.T("Укажите причину прекращения обучения.");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _requestService.EndTutoringAsync(
                EndingTutor.TutorId,
                new EndTutoringRequest { Reason = EndReason });
            if (result.IsSuccess)
            {
                CancelEnding();
                await LoadAsync();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось прекратить обучение."));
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

    private async Task OpenAssignmentsAsync()
    {
        await Shell.Current.GoToAsync("//assignments");
    }
}

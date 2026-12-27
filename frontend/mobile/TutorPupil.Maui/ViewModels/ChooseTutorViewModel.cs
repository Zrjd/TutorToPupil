using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ChooseTutorViewModel : BaseListViewModel<TutorCardDto>
{
    private readonly ITutorCatalogService _catalogService;
    private readonly ITutorInviteService _inviteService;
    private readonly IStudentRequestService _requestService;
    private readonly ObservableCollection<string> _levels = new();
    private bool _denied;
    private string? _successMessage;
    private string _inviteCode = string.Empty;
    private string _inviteCodeInput = string.Empty;
    private string _goal = string.Empty;
    private string? _selectedLevel;
    private TutorCardDto? _selectedTutor;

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

    public string InviteCodeInput
    {
        get => _inviteCodeInput;
        set => SetProperty(ref _inviteCodeInput, value);
    }

    public string Goal
    {
        get => _goal;
        set => SetProperty(ref _goal, value);
    }

    public string? SelectedLevel
    {
        get => _selectedLevel;
        set => SetProperty(ref _selectedLevel, value);
    }

    public ObservableCollection<string> Levels => _levels;

    public TutorCardDto? SelectedTutor
    {
        get => _selectedTutor;
        private set
        {
            if (SetProperty(ref _selectedTutor, value))
            {
                OnPropertyChanged(nameof(HasSelectedTutor));
                OnPropertyChanged(nameof(SelectedTutorLevelsText));
            }
        }
    }

    public bool HasSelectedTutor => SelectedTutor is not null;
    public string SelectedTutorLevelsText => SelectedTutor is null
        ? string.Empty
        : I18n.Format("Уровни: {0}", string.Join(", ", SelectedTutor.Levels));

    public bool IsEmpty => Items.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand ResolveCodeCommand => new AsyncRelayCommand(ResolveCodeAsync);
    public ICommand SelectTutorCommand => new RelayCommand<TutorCardDto>(SelectTutor);
    public ICommand SubmitRequestCommand => new AsyncRelayCommand(SubmitRequestAsync);
    public ICommand OpenInviteCommand => new Command(() => Shell.Current.GoToAsync("invite"));

    public ChooseTutorViewModel(
        ITutorCatalogService catalogService,
        ITutorInviteService inviteService,
        IStudentRequestService requestService)
    {
        _catalogService = catalogService;
        _inviteService = inviteService;
        _requestService = requestService;
        Title = I18n.T("Выбрать репетитора");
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
        try
        {
            var result = await _catalogService.GetCatalogAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<TutorCardDto>(result.Value);
                OnPropertyChanged(nameof(IsEmpty));
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось загрузить каталог."));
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

    private void SelectTutor(TutorCardDto? tutor)
    {
        if (tutor is null) return;
        _inviteCode = string.Empty;
        SetSelectedTutor(tutor);
        ErrorMessage = null;
        SuccessMessage = null;
    }

    private void SetSelectedTutor(TutorCardDto tutor)
    {
        SelectedTutor = tutor;
        Levels.Clear();
        foreach (var level in tutor.Levels)
            Levels.Add(level);
        SelectedLevel = null;
        Goal = string.Empty;
    }

    private async Task ResolveCodeAsync()
    {
        if (string.IsNullOrWhiteSpace(InviteCodeInput))
        {
            ErrorMessage = I18n.T("Введите код приглашения.");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var code = InviteCodeInput.Trim();
            var result = await _inviteService.ResolveCodeAsync(code);
            if (result.IsSuccess && result.Value is not null)
            {
                _inviteCode = code;
                SetSelectedTutor(result.Value);
                SuccessMessage = I18n.T("Приглашение найдено. Заполните запрос.");
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Приглашение недействительно."));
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

    private async Task SubmitRequestAsync()
    {
        if (SelectedTutor is null)
        {
            ErrorMessage = I18n.T("Выберите репетитора.");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _requestService.CreateAsync(new CreateStudentRequestRequest
            {
                TutorId = SelectedTutor.Id,
                Goal = Goal,
                LevelCode = SelectedLevel ?? string.Empty,
                InviteCode = string.IsNullOrWhiteSpace(_inviteCode) ? null : _inviteCode
            });
            if (result.IsSuccess)
            {
                await Shell.Current.GoToAsync("//my-teachers");
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось отправить запрос."));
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

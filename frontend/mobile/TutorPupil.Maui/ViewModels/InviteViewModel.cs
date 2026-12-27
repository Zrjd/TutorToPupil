using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class InviteViewModel : BaseViewModel
{
    private readonly ITutorInviteService _inviteService;
    private readonly IStudentRequestService _requestService;
    private readonly ObservableCollection<string> _levels = new();
    private string _inviteTokenInput = string.Empty;
    private string _goal = string.Empty;
    private string? _selectedLevel;
    private string? _resolvedToken;
    private TutorCardDto? _tutor;
    private bool _denied;
    private string? _successMessage;

    public string InviteTokenInput
    {
        get => _inviteTokenInput;
        set => SetProperty(ref _inviteTokenInput, value);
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

    public TutorCardDto? Tutor
    {
        get => _tutor;
        private set
        {
            if (SetProperty(ref _tutor, value))
            {
                OnPropertyChanged(nameof(HasTutor));
                OnPropertyChanged(nameof(TutorLevelsText));
            }
        }
    }

    public bool HasTutor => Tutor is not null;
    public string TutorLevelsText => Tutor is null ? string.Empty : I18n.Format("Уровни: {0}", string.Join(", ", Tutor.Levels));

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

    public ICommand ResolveCommand => new AsyncRelayCommand(ResolveAsync);
    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
    public ICommand OpenChooseTutorCommand => new Command(() => Shell.Current.GoToAsync("//choose-tutor"));

    public InviteViewModel(ITutorInviteService inviteService, IStudentRequestService requestService)
    {
        _inviteService = inviteService;
        _requestService = requestService;
        Title = I18n.T("Приглашение");
    }

    public async Task LoadAsync()
    {
        Denied = !AppSession.IsRole("Pupil");
    }

    private async Task ResolveAsync()
    {
        ErrorMessage = null;
        SuccessMessage = null;
        if (string.IsNullOrWhiteSpace(InviteTokenInput))
        {
            ErrorMessage = I18n.T("Введите токен или ссылку приглашения.");
            return;
        }

        var token = ExtractToken(InviteTokenInput);
        IsBusy = true;
        try
        {
            var result = await _inviteService.ResolveTokenAsync(token);
            if (result.IsSuccess && result.Value is not null)
            {
                _resolvedToken = token;
                Tutor = result.Value;
                Levels.Clear();
                foreach (var level in result.Value.Levels)
                    Levels.Add(level);
                SelectedLevel = null;
                SuccessMessage = I18n.T("Приглашение найдено. Заполните запрос.");
            }
            else
            {
                Tutor = null;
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

    private async Task SubmitAsync()
    {
        if (Tutor is null || string.IsNullOrWhiteSpace(_resolvedToken))
        {
            ErrorMessage = I18n.T("Сначала найдите репетитора по приглашению.");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _requestService.CreateAsync(new CreateStudentRequestRequest
            {
                TutorId = Tutor.Id,
                Goal = Goal,
                LevelCode = SelectedLevel ?? string.Empty,
                InviteToken = _resolvedToken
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

    private static string ExtractToken(string input)
    {
        var value = input.Trim();
        var marker = "/invite/";
        var index = value.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index >= 0)
        {
            value = value[(index + marker.Length)..];
        }

        var queryIndex = value.IndexOf('?');
        if (queryIndex >= 0)
        {
            value = value[..queryIndex];
        }

        return value.Trim('/');
    }
}

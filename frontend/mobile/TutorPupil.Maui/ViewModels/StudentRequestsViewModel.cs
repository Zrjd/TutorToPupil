using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class StudentRequestsViewModel : BaseListViewModel<StudentRequestDto>
{
    private readonly IStudentRequestService _requestService;
    private bool _denied;
    private string? _successMessage;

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

    public bool IsEmpty => Items.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand AcceptCommand => new AsyncRelayCommand<StudentRequestDto>(AcceptAsync);
    public ICommand DeclineCommand => new AsyncRelayCommand<StudentRequestDto>(DeclineAsync);
    public ICommand OpenChatCommand => new AsyncRelayCommand<int>(OpenChatAsync);

    public StudentRequestsViewModel(IStudentRequestService requestService)
    {
        _requestService = requestService;
        Title = I18n.T("Заявки учеников");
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
            var result = await _requestService.GetTutorRequestsAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<StudentRequestDto>(result.Value);
                OnPropertyChanged(nameof(IsEmpty));
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось загрузить заявки."));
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

    private async Task AcceptAsync(StudentRequestDto? request)
    {
        if (request is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _requestService.AcceptAsync(request.Id);
            if (result.IsSuccess)
            {
                SuccessMessage = I18n.T("Ученик принят.");
                await LoadAsync();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось принять заявку."));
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

    private async Task DeclineAsync(StudentRequestDto? request)
    {
        if (request is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _requestService.DeclineAsync(request.Id);
            if (result.IsSuccess)
            {
                SuccessMessage = I18n.T("Заявка отклонена. Её можно принять позже из переписки.");
                await LoadAsync();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось отклонить заявку."));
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

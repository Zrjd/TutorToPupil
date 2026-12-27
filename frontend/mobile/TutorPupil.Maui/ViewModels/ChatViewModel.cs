using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ChatViewModel : BaseListViewModel<MessageDto>
{
    private readonly IConversationService _conversationService;
    private readonly IStudentRequestService _requestService;
    private int _conversationId;
    private int _requestedConversationId;
    private bool _suppressSelectionLoad;
    private string _newMessage = string.Empty;
    private ConversationOption? _selectedConversation;
    private StudentRequestDto? _request;

    public ObservableCollection<ConversationOption> Conversations { get; } = new();

    public string NewMessage
    {
        get => _newMessage;
        set => SetProperty(ref _newMessage, value);
    }

    public ConversationOption? SelectedConversation
    {
        get => _selectedConversation;
        set
        {
            if (SetProperty(ref _selectedConversation, value))
            {
                OnPropertyChanged(nameof(SelectedConversationPreview));
                if (!_suppressSelectionLoad && value is not null)
                {
                    _conversationId = value.Id;
                    _ = LoadConversationAsync();
                }
            }
        }
    }

    public string SelectedConversationPreview => SelectedConversation?.Preview ?? string.Empty;

    public StudentRequestDto? Request
    {
        get => _request;
        private set
        {
            if (SetProperty(ref _request, value))
            {
                OnPropertyChanged(nameof(HasRequest));
                OnPropertyChanged(nameof(CanManageRequest));
                OnPropertyChanged(nameof(CanDeclineRequest));
                OnPropertyChanged(nameof(RequestStatusText));
                OnPropertyChanged(nameof(RequestGoalText));
            }
        }
    }

    public bool HasRequest => Request is not null;
    public bool CanManageRequest =>
        Request is not null && AppSession.IsRole("Tutor") && Request.Status != "Accepted";
    public bool CanDeclineRequest => CanManageRequest && Request?.Status == "Pending";
    public string RequestStatusText => Request is null
        ? string.Empty
        : I18n.Format("Заявка: {0}", ResultFormatting.RequestStatus(Request.Status));
    public string RequestGoalText => Request is null
        ? string.Empty
        : I18n.Format("Цель: {0} · Уровень: {1}", Request.Goal, Request.LevelCode);

    public ICommand LoadCommand => new AsyncRelayCommand(LoadConversationsAsync);
    public ICommand SendMessageCommand => new AsyncRelayCommand(SendMessageAsync);
    public ICommand AcceptRequestCommand => new AsyncRelayCommand(AcceptRequestAsync);
    public ICommand DeclineRequestCommand => new AsyncRelayCommand(DeclineRequestAsync);

    public ChatViewModel(
        IConversationService conversationService,
        IStudentRequestService requestService)
    {
        _conversationService = conversationService;
        _requestService = requestService;
        Title = I18n.T("Чат");
    }

    public void SetConversationId(int id)
    {
        _requestedConversationId = id;
    }

    public async Task LoadConversationsAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _conversationService.GetMineAsync();
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить беседы");
                return;
            }

            var targetId = _requestedConversationId > 0
                ? _requestedConversationId
                : SelectedConversation?.Id ?? _conversationId;

            Conversations.Clear();
            foreach (var conversation in result.Value)
            {
                var title = string.IsNullOrWhiteSpace(conversation.Title)
                    ? (conversation.Kind == "Direct" ? I18n.T("Личный диалог") : I18n.T("Групповой чат"))
                    : conversation.Title;
                var preview = conversation.LastMessage is null
                    ? conversation.CreatedAt.ToLocalTime().ToString("g", I18n.CurrentCulture)
                    : $"{conversation.LastMessage.SenderUserId}: {conversation.LastMessage.Body}";
                Conversations.Add(new ConversationOption(conversation.Id, title, preview));
            }

            ConversationOption? target = null;
            if (targetId > 0)
            {
                target = Conversations.FirstOrDefault(c => c.Id == targetId);
                if (target is null)
                {
                    target = new ConversationOption(targetId, I18n.Format("Диалог #{0}", targetId), string.Empty);
                    Conversations.Add(target);
                }
            }

            target ??= Conversations.FirstOrDefault();
            _requestedConversationId = 0;

            if (target is null)
            {
                _conversationId = 0;
                _suppressSelectionLoad = true;
                SelectedConversation = null;
                _suppressSelectionLoad = false;
                Items = new ObservableCollection<MessageDto>();
                Request = null;
                return;
            }

            _suppressSelectionLoad = true;
            SelectedConversation = target;
            _suppressSelectionLoad = false;
            _conversationId = target.Id;
            await LoadConversationAsync();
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

    private async Task LoadConversationAsync()
    {
        await LoadMessagesAsync();
        await LoadRequestAsync();
    }

    public async Task LoadMessagesAsync()
    {
        var conversationId = _conversationId;
        if (conversationId <= 0) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _conversationService.GetMessagesAsync(conversationId);

            // The user may have switched conversations while this request was
            // in flight; never let an older response overwrite the new list.
            if (conversationId != _conversationId)
            {
                return;
            }

            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<MessageDto>(result.Value);
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить сообщения");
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

    private async Task LoadRequestAsync()
    {
        var conversationId = _conversationId;
        if (conversationId <= 0)
        {
            Request = null;
            return;
        }

        try
        {
            var result = await _requestService.GetByConversationAsync(conversationId);
            if (conversationId != _conversationId) return;
            Request = result.IsSuccess ? result.Value : null;
        }
        catch
        {
            Request = null;
        }
    }

    public async Task SendMessageAsync()
    {
        if (_conversationId <= 0)
        {
            ErrorMessage = I18n.T("Сначала выберите беседу");
            return;
        }

        if (string.IsNullOrWhiteSpace(NewMessage)) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _conversationService.SendMessageAsync(
                _conversationId,
                new SendMessageRequest(NewMessage));
            if (result.IsSuccess && result.Value is not null)
            {
                Items.Add(result.Value);
                NewMessage = string.Empty;
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось отправить сообщение");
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

    private async Task AcceptRequestAsync()
    {
        if (Request is null) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _requestService.AcceptAsync(Request.Id);
            if (result.IsSuccess && result.Value is not null)
            {
                Request = result.Value;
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

    private async Task DeclineRequestAsync()
    {
        if (Request is null) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _requestService.DeclineAsync(Request.Id);
            if (result.IsSuccess && result.Value is not null)
            {
                Request = result.Value;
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
}

public sealed record ConversationOption(int Id, string Display, string Preview);

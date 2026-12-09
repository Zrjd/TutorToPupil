using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class ChatViewModel : BaseListViewModel<MessageDto>
{
    private readonly IConversationService _conversationService;
    private int _conversationId;
    private string _newMessage = string.Empty;
    private ConversationOption? _selectedConversation;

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
            if (SetProperty(ref _selectedConversation, value) && value is not null)
            {
                _conversationId = value.Id;
                _ = LoadMessagesAsync();
            }
        }
    }

    public ICommand LoadCommand => new AsyncRelayCommand(LoadConversationsAsync);
    public ICommand SendMessageCommand => new AsyncRelayCommand(SendMessageAsync);

    public ChatViewModel(IConversationService conversationService)
    {
        _conversationService = conversationService;
        Title = "Чат";
    }

    public void SetConversationId(int id)
    {
        _conversationId = id;
        _ = LoadMessagesAsync();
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
                ErrorMessage = result.Detail ?? "Не удалось загрузить беседы";
                return;
            }

            var previousId = SelectedConversation?.Id;
            Conversations.Clear();
            foreach (var conversation in result.Value)
            {
                Conversations.Add(new ConversationOption(
                    conversation.Id,
                    string.IsNullOrWhiteSpace(conversation.Title)
                        ? $"Беседа #{conversation.Id} ({conversation.Kind})"
                        : conversation.Title));
            }

            SelectedConversation = Conversations.FirstOrDefault(c => c.Id == previousId)
                ?? Conversations.FirstOrDefault();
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
                ErrorMessage = result.Detail ?? "Не удалось загрузить сообщения";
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

    public async Task SendMessageAsync()
    {
        if (_conversationId <= 0)
        {
            ErrorMessage = "Сначала выберите беседу";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewMessage)) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _conversationService.SendMessageAsync(_conversationId, new SendMessageRequest(NewMessage));
            if (result.IsSuccess && result.Value is not null)
            {
                Items.Add(result.Value);
                NewMessage = string.Empty;
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось отправить сообщение";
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

public sealed record ConversationOption(int Id, string Display);

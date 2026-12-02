using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class ChatViewModel : BaseListViewModel<MessageDto>
{
    private readonly IConversationService _conversationService;
    private int _conversationId;

    public string NewMessage { get; set; } = string.Empty;

    public ICommand LoadMessagesCommand => new AsyncRelayCommand(LoadMessagesAsync);
    public ICommand SendMessageCommand => new AsyncRelayCommand(SendMessageAsync);

    public ChatViewModel(IConversationService conversationService)
    {
        _conversationService = conversationService;
        Title = "Чат";
    }

    public void SetConversationId(int id) => _conversationId = id;

    public async Task LoadMessagesAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _conversationService.GetMessagesAsync(_conversationId);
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
        if (string.IsNullOrWhiteSpace(NewMessage)) return;

        IsBusy = true;
        try
        {
            var result = await _conversationService.SendMessageAsync(_conversationId,
                new TutorPupil.Client.Contracts.Requests.SendMessageRequest(NewMessage));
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
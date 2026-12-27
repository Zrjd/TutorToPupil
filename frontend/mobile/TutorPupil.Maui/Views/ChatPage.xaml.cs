using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ChatPage : ContentPage, IQueryAttributable
{
    private readonly ChatViewModel _viewModel;
    private int _requestedConversationId;

    public ChatPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<ChatViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        var key = query.ContainsKey("conversationId") ? "conversationId" : "id";
        if (query.TryGetValue(key, out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _requestedConversationId = id;
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_requestedConversationId > 0)
        {
            _viewModel.SetConversationId(_requestedConversationId);
            _requestedConversationId = 0;
        }
        await _viewModel.LoadConversationsAsync();
    }
}

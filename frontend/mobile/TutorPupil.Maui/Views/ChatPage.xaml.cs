namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class ChatPage : ContentPage
{
    public ChatPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ChatViewModel>();
    }
}
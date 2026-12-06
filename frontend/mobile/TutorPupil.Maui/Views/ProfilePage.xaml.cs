namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ProfileViewModel>();
    }
}
using TutorPupil.Maui;
using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<LoginViewModel>();
    }
}
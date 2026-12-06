using TutorPupil.Maui;
using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class RegisterPage : ContentPage
{
    public RegisterPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<RegisterViewModel>();
    }
}
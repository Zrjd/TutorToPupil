using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ForgotPasswordPage : ContentPage
{
    public ForgotPasswordPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ForgotPasswordViewModel>();
    }
}

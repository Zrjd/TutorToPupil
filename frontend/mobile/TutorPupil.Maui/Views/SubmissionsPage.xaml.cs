namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class SubmissionsPage : ContentPage
{
    public SubmissionsPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<SubmissionsViewModel>();
    }
}
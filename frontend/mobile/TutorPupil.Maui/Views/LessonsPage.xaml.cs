namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class LessonsPage : ContentPage
{
    public LessonsPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<LessonsViewModel>();
    }
}
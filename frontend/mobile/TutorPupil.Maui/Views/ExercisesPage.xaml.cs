namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class ExercisesPage : ContentPage
{
    public ExercisesPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ExercisesViewModel>();
    }
}
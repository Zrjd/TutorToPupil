namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class AssignmentsPage : ContentPage
{
    public AssignmentsPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<AssignmentsViewModel>();
    }
}
using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class AssignmentDetailPage : ContentPage
{
    public AssignmentDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<AssignmentDetailViewModel>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is AssignmentDetailViewModel vm &&
            Shell.Current.CurrentState.Location.OriginalString.Contains("id="))
        {
            var id = int.Parse(Shell.Current.CurrentState.Location.OriginalString.Split("id=")[1].Split('&')[0]);
            vm.SetAssignmentId(id);
        }
    }
}
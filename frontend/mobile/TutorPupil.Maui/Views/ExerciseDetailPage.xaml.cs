using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ExerciseDetailPage : ContentPage
{
    public ExerciseDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ExerciseDetailViewModel>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is ExerciseDetailViewModel vm &&
            Shell.Current.CurrentState.Location.OriginalString.Contains("id="))
        {
            var id = int.Parse(Shell.Current.CurrentState.Location.OriginalString.Split("id=")[1].Split('&')[0]);
            vm.SetExerciseId(id);
        }
    }
}
using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class CreateExercisePage : ContentPage
{
    public CreateExercisePage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<CreateExerciseViewModel>();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is CreateExerciseViewModel vm)
        {
            var loc = Shell.Current.CurrentState.Location.OriginalString;
            if (loc.Contains("type="))
            {
                var type = loc.Split("type=")[1].Split('&')[0];
                vm.SetExerciseType(type);
            }
            if (loc.Contains("id="))
            {
                var id = int.Parse(loc.Split("id=")[1].Split('&')[0]);
                vm.SetEditExercise(id);
            }
        }
    }
}
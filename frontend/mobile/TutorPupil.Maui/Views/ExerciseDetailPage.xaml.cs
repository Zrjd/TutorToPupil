using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ExerciseDetailPage : ContentPage, IQueryAttributable
{
    private int _exerciseId;

    public ExerciseDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<ExerciseDetailViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _exerciseId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not ExerciseDetailViewModel vm) return;

        vm.SetExerciseId(_exerciseId);
        await vm.LoadAsync();
    }
}

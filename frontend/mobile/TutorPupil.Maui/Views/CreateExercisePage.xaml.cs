using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class CreateExercisePage : ContentPage, IQueryAttributable
{
    private string? _type;
    private int _exerciseId;

    public CreateExercisePage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<CreateExerciseViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("type", out var rawType))
        {
            _type = Convert.ToString(rawType);
        }

        if (query.TryGetValue("id", out var rawId) && int.TryParse(Convert.ToString(rawId), out var id))
        {
            _exerciseId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not CreateExerciseViewModel vm) return;

        if (!string.IsNullOrWhiteSpace(_type))
        {
            vm.SetExerciseType(_type);
        }

        if (_exerciseId > 0)
        {
            vm.SetEditExercise(_exerciseId);
        }

        await vm.LoadAsync();
    }
}

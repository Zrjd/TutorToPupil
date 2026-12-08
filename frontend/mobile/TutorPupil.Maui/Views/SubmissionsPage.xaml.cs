using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class SubmissionsPage : ContentPage, IQueryAttributable
{
    private readonly SubmissionsViewModel _viewModel;
    private int _assignmentId;

    public SubmissionsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<SubmissionsViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("assignmentId", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _assignmentId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        _viewModel.SetAssignmentId(_assignmentId);
        await _viewModel.LoadSubmissionsAsync();
    }
}

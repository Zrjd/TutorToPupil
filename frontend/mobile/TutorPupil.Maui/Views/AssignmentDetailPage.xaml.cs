using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class AssignmentDetailPage : ContentPage, IQueryAttributable
{
    private int _assignmentId;

    public AssignmentDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<AssignmentDetailViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _assignmentId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not AssignmentDetailViewModel vm) return;

        vm.SetAssignmentId(_assignmentId);
        await vm.LoadAsync();
    }
}

using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class AssignmentsPage : ContentPage
{
    private readonly AssignmentsViewModel _viewModel;

    public AssignmentsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<AssignmentsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAssignmentsAsync();
    }
}

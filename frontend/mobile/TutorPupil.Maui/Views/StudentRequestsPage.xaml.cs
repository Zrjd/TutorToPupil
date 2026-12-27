using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class StudentRequestsPage : ContentPage
{
    private readonly StudentRequestsViewModel _viewModel;

    public StudentRequestsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<StudentRequestsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class MyStudentsPage : ContentPage
{
    private readonly MyStudentsViewModel _viewModel;

    public MyStudentsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<MyStudentsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

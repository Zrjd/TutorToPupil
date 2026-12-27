using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class MyTeachersPage : ContentPage
{
    private readonly MyTeachersViewModel _viewModel;

    public MyTeachersPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<MyTeachersViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

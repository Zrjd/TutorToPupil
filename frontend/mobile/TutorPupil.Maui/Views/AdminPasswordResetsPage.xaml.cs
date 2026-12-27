using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class AdminPasswordResetsPage : ContentPage
{
    private readonly AdminPasswordResetsViewModel _viewModel;

    public AdminPasswordResetsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<AdminPasswordResetsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ChooseTutorPage : ContentPage
{
    private readonly ChooseTutorViewModel _viewModel;

    public ChooseTutorPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<ChooseTutorViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

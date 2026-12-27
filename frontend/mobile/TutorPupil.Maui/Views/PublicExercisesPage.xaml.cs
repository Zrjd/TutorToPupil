using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class PublicExercisesPage : ContentPage
{
    private readonly PublicExercisesViewModel _viewModel;

    public PublicExercisesPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<PublicExercisesViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadPublicExercisesAsync();
    }
}

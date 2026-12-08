using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class DictionaryPage : ContentPage
{
    private readonly DictionaryViewModel _viewModel;

    public DictionaryPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<DictionaryViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadDictionaryAsync();
    }
}

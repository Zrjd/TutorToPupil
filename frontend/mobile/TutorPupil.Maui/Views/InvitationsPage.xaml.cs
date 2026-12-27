using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class InvitationsPage : ContentPage
{
    private readonly InvitationsViewModel _viewModel;

    public InvitationsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<InvitationsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

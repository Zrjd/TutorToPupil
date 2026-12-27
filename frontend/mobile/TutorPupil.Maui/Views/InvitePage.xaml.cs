using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class InvitePage : ContentPage
{
    private readonly InviteViewModel _viewModel;

    public InvitePage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<InviteViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadAsync();
    }
}

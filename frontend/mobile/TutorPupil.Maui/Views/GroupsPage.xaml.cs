using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class GroupsPage : ContentPage
{
    private readonly GroupsViewModel _viewModel;

    public GroupsPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<GroupsViewModel>();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadGroupsAsync();
    }
}

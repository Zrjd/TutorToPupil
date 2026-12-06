namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class GroupsPage : ContentPage
{
    public GroupsPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<GroupsViewModel>();
    }
}
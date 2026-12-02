namespace TutorPupil.Maui.Views;

public partial class AssignmentDetailPage : ContentPage
{
    public AssignmentDetailPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (BindingContext is vm.AssignmentDetailViewModel vm && Navigation.Parameter is int id)
            vm.SetAssignmentId(id);
    }
}
namespace TutorPupil.Maui.Views;

public partial class GroupDetailPage : ContentPage
{
    public GroupDetailPage()
    {
        InitializeComponent();
    }

    protected override void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is vm.GroupDetailViewModel vm &&
            Shell.Current.CurrentState.Location.OriginalString.Contains("id="))
        {
            var id = int.Parse(Shell.Current.CurrentState.Location.OriginalString.Split("id=")[1].Split('&')[0]);
            vm.SetGroupId(id);
        }
    }
}
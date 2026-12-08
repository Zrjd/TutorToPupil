using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class GroupDetailPage : ContentPage, IQueryAttributable
{
    private int _groupId;

    public GroupDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<GroupDetailViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _groupId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not GroupDetailViewModel vm) return;

        vm.SetGroupId(_groupId);
        await vm.LoadAsync();
    }
}

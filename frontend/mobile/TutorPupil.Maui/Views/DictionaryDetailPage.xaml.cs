using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class DictionaryDetailPage : ContentPage, IQueryAttributable
{
    private int? _entryId;

    public DictionaryDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<DictionaryDetailViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _entryId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not DictionaryDetailViewModel vm) return;

        vm.SetEntryId(_entryId);
        await vm.LoadAsync();
    }
}

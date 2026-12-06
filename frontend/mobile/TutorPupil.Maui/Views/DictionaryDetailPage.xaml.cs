namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class DictionaryDetailPage : ContentPage
{
    public DictionaryDetailPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<DictionaryDetailViewModel>();
    }
}
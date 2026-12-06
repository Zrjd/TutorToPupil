namespace TutorPupil.Maui.Views;

using TutorPupil.Maui.ViewModels;

public partial class DictionaryPage : ContentPage
{
    public DictionaryPage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<DictionaryViewModel>();
    }
}
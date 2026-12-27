using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class ResetPasswordPage : ContentPage, IQueryAttributable
{
    private readonly ResetPasswordViewModel _viewModel;
    private string? _email;
    private string? _token;

    public ResetPasswordPage()
    {
        InitializeComponent();
        BindingContext = _viewModel = MauiProgram.Services.GetRequiredService<ResetPasswordViewModel>();
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _email = query.TryGetValue("email", out var email) ? Uri.UnescapeDataString(Convert.ToString(email) ?? string.Empty) : null;
        _token = query.TryGetValue("token", out var token) ? Uri.UnescapeDataString(Convert.ToString(token) ?? string.Empty) : null;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.SetLink(_email, _token);
    }
}

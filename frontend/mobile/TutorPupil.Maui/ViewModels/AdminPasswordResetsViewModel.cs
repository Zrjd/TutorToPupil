using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class AdminPasswordResetsViewModel : BaseViewModel
{
    private readonly IPasswordResetAdminService _adminService;
    private List<PasswordResetJournalDto> _entries = new();
    private bool _denied;
    private string _emailFilter = string.Empty;
    private string _statusFilter = string.Empty;
    private string _fromDateText = string.Empty;
    private string _toDateText = string.Empty;

    public ObservableCollection<PasswordResetJournalDto> Items { get; } = new();

    public bool Denied
    {
        get => _denied;
        private set => SetProperty(ref _denied, value);
    }

    public string EmailFilter
    {
        get => _emailFilter;
        set { if (SetProperty(ref _emailFilter, value)) ApplyFilters(); }
    }

    public string StatusFilter
    {
        get => _statusFilter;
        set { if (SetProperty(ref _statusFilter, value)) ApplyFilters(); }
    }

    public string FromDateText
    {
        get => _fromDateText;
        set { if (SetProperty(ref _fromDateText, value)) ApplyFilters(); }
    }

    public string ToDateText
    {
        get => _toDateText;
        set { if (SetProperty(ref _toDateText, value)) ApplyFilters(); }
    }

    public IReadOnlyList<string> Statuses { get; } = new[] { "", "Sent", "Failed", "UnknownEmail" };
    public bool IsEmpty => Items.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);

    public AdminPasswordResetsViewModel(IPasswordResetAdminService adminService)
    {
        _adminService = adminService;
        Title = I18n.T("Журнал сбросов");
    }

    public async Task LoadAsync()
    {
        Denied = !AppSession.IsRole("Admin");
        if (Denied) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _adminService.GetJournalAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                _entries = result.Value.ToList();
                ApplyFilters();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось загрузить журнал."));
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ApplyFilters()
    {
        var email = EmailFilter.Trim();
        var status = StatusFilter ?? string.Empty;
        DateTime? from = DateTime.TryParse(FromDateText, out var f) ? f.Date : null;
        DateTime? to = DateTime.TryParse(ToDateText, out var t) ? t.Date.AddDays(1) : null;

        var filtered = _entries.Where(e =>
            (email.Length == 0 || e.Email.Contains(email, StringComparison.OrdinalIgnoreCase)) &&
            (status.Length == 0 || e.DeliveryStatus == status) &&
            (from is null || e.RequestedAt >= from.Value) &&
            (to is null || e.RequestedAt < to.Value));

        Items.Clear();
        foreach (var entry in filtered)
            Items.Add(entry);
        OnPropertyChanged(nameof(IsEmpty));
    }
}

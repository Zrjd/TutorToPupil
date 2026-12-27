using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class InvitationsViewModel : BaseViewModel
{
    private readonly ITutorInviteService _inviteService;
    private bool _denied;
    private string? _successMessage;

    public ObservableCollection<InviteItem> Items { get; } = new();

    public bool Denied
    {
        get => _denied;
        private set => SetProperty(ref _denied, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public bool IsEmpty => Items.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand CreateSharedCommand => new AsyncRelayCommand(() => CreateAsync("Shared"));
    public ICommand CreatePersonalCommand => new AsyncRelayCommand(() => CreateAsync("Personal"));
    public ICommand RevokeCommand => new AsyncRelayCommand<InviteItem>(RevokeAsync);
    public ICommand CopyCommand => new AsyncRelayCommand<string>(CopyAsync);

    public InvitationsViewModel(ITutorInviteService inviteService)
    {
        _inviteService = inviteService;
        Title = I18n.T("Приглашения");
    }

    public async Task LoadAsync()
    {
        Denied = !AppSession.IsRole("Tutor");
        if (Denied)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _inviteService.GetMineAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                Items.Clear();
                foreach (var invite in result.Value)
                {
                    var typeLabel = invite.Type == "Shared" ? I18n.T("Общее") : I18n.T("Персональное");
                    var statusLabel = invite.IsRevoked
                        ? I18n.T("Отозвано")
                        : invite.Type == "Personal" && invite.UsedAt is not null
                            ? I18n.T("Использовано")
                            : I18n.T("Активно");
                    Items.Add(new InviteItem(
                        invite.Id,
                        typeLabel,
                        invite.Token,
                        invite.Code,
                        statusLabel,
                        !invite.IsRevoked,
                        invite.CreatedAt));
                }
                OnPropertyChanged(nameof(IsEmpty));
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось загрузить приглашения."));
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

    private async Task CreateAsync(string type)
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _inviteService.CreateAsync(new CreateTutorInviteRequest { Type = type });
            if (result.IsSuccess)
            {
                SuccessMessage = I18n.T("Приглашение создано.");
                await LoadAsync();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось создать приглашение."));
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

    private async Task RevokeAsync(InviteItem? invite)
    {
        if (invite is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _inviteService.RevokeAsync(invite.Id);
            if (result.IsSuccess)
            {
                SuccessMessage = I18n.T("Приглашение отозвано.");
                await LoadAsync();
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось отозвать приглашение."));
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

    private async Task CopyAsync(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        try
        {
            await Clipboard.Default.SetTextAsync(text);
            SuccessMessage = I18n.T("Скопировано в буфер обмена.");
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}

public sealed record InviteItem(
    int Id,
    string TypeLabel,
    string Token,
    string Code,
    string StatusLabel,
    bool CanRevoke,
    DateTime CreatedAt);

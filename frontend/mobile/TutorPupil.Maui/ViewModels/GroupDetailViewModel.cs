using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class GroupDetailViewModel : BaseViewModel
{
    private readonly IGroupService _groupService;
    private int _groupId;

    private GroupDto? _group;

    public GroupDto? Group
    {
        get => _group;
        private set => SetProperty(ref _group, value);
    }
    public ObservableCollection<GroupMemberDto> Members { get; } = new();

    public string NewMemberId { get; set; } = string.Empty;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand AddMemberCommand => new AsyncRelayCommand(AddMemberAsync);
    public ICommand RemoveMemberCommand => new AsyncRelayCommand<int>(RemoveMemberAsync);
    public ICommand ArchiveCommand => new AsyncRelayCommand(ArchiveAsync);
    public ICommand UnarchiveCommand => new AsyncRelayCommand(UnarchiveAsync);

    public GroupDetailViewModel(IGroupService groupService)
    {
        _groupService = groupService;
        Title = "Группа";
    }

    public void SetGroupId(int id) => _groupId = id;

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _groupService.GetByIdAsync(_groupId);
            if (result.IsSuccess && result.Value is not null)
            {
                Group = result.Value.Group;
                Title = Group.Name;
                Members.Clear();
                foreach (var member in result.Value.Members)
                    Members.Add(member);
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить группу";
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

    private async Task AddMemberAsync()
    {
        if (!int.TryParse(NewMemberId, out int pupilId)) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _groupService.AddMemberAsync(_groupId, new AddGroupMemberRequest(pupilId));
            if (result.IsSuccess && result.Value is not null)
            {
                Members.Add(result.Value);
                NewMemberId = string.Empty;
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось добавить участника";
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

    private async Task RemoveMemberAsync(int memberId)
    {
        IsBusy = true;
        try
        {
            var result = await _groupService.RemoveMemberAsync(_groupId, memberId);
            if (result.IsSuccess)
                Members.Remove(Members.FirstOrDefault(m => m.Id == memberId)!);
            else
                ErrorMessage = result.Detail ?? "Не удалось удалить участника";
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

    private async Task ArchiveAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _groupService.ArchiveAsync(_groupId);
            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? "Ошибка архивации";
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

    private async Task UnarchiveAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _groupService.UnarchiveAsync(_groupId);
            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? "Ошибка разархивации";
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
}
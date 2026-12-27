using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class GroupsViewModel : BaseListViewModel<GroupDto>
{
    private readonly IGroupService _groupService;

    public ICommand LoadGroupsCommand => new AsyncRelayCommand(LoadGroupsAsync);
    public ICommand CreateGroupCommand => new AsyncRelayCommand(CreateGroupAsync);
    public ICommand OpenGroupCommand => new AsyncRelayCommand<GroupDto>(OpenGroupAsync);

    public string NewGroupName { get; set; } = string.Empty;

    public GroupsViewModel(IGroupService groupService)
    {
        _groupService = groupService;
        Title = I18n.T("Мои группы");
    }

    public async Task LoadGroupsAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _groupService.GetMineAsync();
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<GroupDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить группы");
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

    private async Task CreateGroupAsync()
    {
        if (string.IsNullOrWhiteSpace(NewGroupName)) return;

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _groupService.CreateAsync(new CreateGroupRequest(NewGroupName));
            if (result.IsSuccess && result.Value is not null)
            {
                Items.Add(result.Value);
                NewGroupName = string.Empty;
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось создать группу");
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

    private async Task OpenGroupAsync(GroupDto? group)
    {
        if (group is null) return;
        await Shell.Current.GoToAsync($"groupdetail?id={group.Id}");
    }
}
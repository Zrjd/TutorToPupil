using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class GroupDetailViewModel : BaseViewModel
{
    private readonly IGroupService _groupService;
    private readonly IStudentRequestService _studentService;
    private int _groupId;
    private GroupDto? _group;
    private ActiveStudentOption? _selectedPupil;
    private string _groupName = string.Empty;
    private string? _successMessage;

    public GroupDto? Group
    {
        get => _group;
        private set
        {
            if (SetProperty(ref _group, value))
            {
                OnPropertyChanged(nameof(GroupCreatedText));
                OnPropertyChanged(nameof(IsArchived));
            }
        }
    }

    public bool IsArchived => Group?.IsArchived == true;
    public string GroupCreatedText => Group is null
        ? string.Empty
        : I18n.Format("Создана: {0}", Group.CreatedAt.ToLocalTime().ToString("g", I18n.CurrentCulture));

    public string GroupName
    {
        get => _groupName;
        set => SetProperty(ref _groupName, value);
    }

    public string? SuccessMessage
    {
        get => _successMessage;
        private set => SetProperty(ref _successMessage, value);
    }

    public ObservableCollection<GroupMemberDto> Members { get; } = new();
    public ObservableCollection<ActiveStudentOption> AvailableStudents { get; } = new();

    public ActiveStudentOption? SelectedPupil
    {
        get => _selectedPupil;
        set => SetProperty(ref _selectedPupil, value);
    }

    public bool HasAvailableStudents => AvailableStudents.Count > 0;
    public bool HasMembers => Members.Count > 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SaveNameCommand => new AsyncRelayCommand(SaveNameAsync);
    public ICommand AddMemberCommand => new AsyncRelayCommand(AddMemberAsync);
    public ICommand RemoveMemberCommand => new AsyncRelayCommand<GroupMemberDto>(RemoveMemberAsync);
    public ICommand ArchiveCommand => new AsyncRelayCommand(ArchiveAsync);
    public ICommand UnarchiveCommand => new AsyncRelayCommand(UnarchiveAsync);

    public GroupDetailViewModel(IGroupService groupService, IStudentRequestService studentService)
    {
        _groupService = groupService;
        _studentService = studentService;
        Title = I18n.T("Группа");
    }

    public void SetGroupId(int id) => _groupId = id;

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            await LoadGroupAsync();
            await LoadStudentsAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadGroupAsync()
    {
        if (_groupId <= 0)
        {
            ErrorMessage = I18n.T("Группа не найдена.");
            return;
        }

        var result = await _groupService.GetByIdAsync(_groupId);
        if (result.IsSuccess && result.Value is not null)
        {
            Group = result.Value.Group;
            Title = Group.Name;
            GroupName = Group.Name;
            Members.Clear();
            foreach (var member in result.Value.Members
                         .OrderBy(m => m.PupilName)
                         .ThenBy(m => m.Id))
            {
                Members.Add(member);
            }
            OnPropertyChanged(nameof(HasMembers));
            RefreshAvailableStudents();
        }
        else
        {
            ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить группу");
        }
    }

    private async Task LoadStudentsAsync()
    {
        var result = await _studentService.GetMyStudentsAsync();
        if (!result.IsSuccess || result.Value is null)
        {
            return;
        }

        _allStudents = result.Value.ToList();
        RefreshAvailableStudents();
    }

    private List<ActiveStudentDto> _allStudents = new();

    private void RefreshAvailableStudents()
    {
        var selectedId = SelectedPupil?.PupilId;
        AvailableStudents.Clear();
        foreach (var student in _allStudents.Where(s => Members.All(m => m.PupilId != s.PupilId)))
        {
            AvailableStudents.Add(new ActiveStudentOption(student.PupilId, student.Name));
        }
        SelectedPupil = AvailableStudents.FirstOrDefault(s => s.PupilId == selectedId);
        OnPropertyChanged(nameof(HasAvailableStudents));
    }

    private async Task SaveNameAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var name = GroupName.Trim();
            if (name.Length == 0)
            {
                ErrorMessage = I18n.T("Название группы не может быть пустым.");
                return;
            }

            var result = await _groupService.UpdateAsync(_groupId, new UpdateGroupRequest(name));
            if (result.IsSuccess && result.Value is not null)
            {
                Group = result.Value;
                GroupName = Group.Name;
                Title = Group.Name;
                SuccessMessage = I18n.T("Название сохранено.");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось сохранить название");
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
        ErrorMessage = null;
        SuccessMessage = null;
        if (SelectedPupil is null)
        {
            ErrorMessage = I18n.T("Выберите ученика.");
            return;
        }

        IsBusy = true;
        try
        {
            var result = await _groupService.AddMemberAsync(
                _groupId,
                new AddGroupMemberRequest(SelectedPupil.PupilId));
            if (result.IsSuccess && result.Value is not null)
            {
                Members.Add(result.Value);
                SortMembers();
                SelectedPupil = null;
                RefreshAvailableStudents();
                SuccessMessage = I18n.T("Ученик добавлен в группу.");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось добавить участника");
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

    private void SortMembers()
    {
        var ordered = Members.OrderBy(m => m.PupilName).ThenBy(m => m.Id).ToList();
        Members.Clear();
        foreach (var member in ordered) Members.Add(member);
        OnPropertyChanged(nameof(HasMembers));
    }

    private async Task RemoveMemberAsync(GroupMemberDto? member)
    {
        if (member is null) return;
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _groupService.RemoveMemberAsync(_groupId, member.PupilId);
            if (result.IsSuccess)
            {
                Members.Remove(member);
                OnPropertyChanged(nameof(HasMembers));
                RefreshAvailableStudents();
                SuccessMessage = I18n.T("Ученик удалён из группы.");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось удалить участника");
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

    private async Task ArchiveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _groupService.ArchiveAsync(_groupId);
            if (result.IsSuccess && Group is not null)
            {
                Group = Group with { IsArchived = true };
                SuccessMessage = I18n.T("Группа перенесена в архив.");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Ошибка архивации");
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

    private async Task UnarchiveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        SuccessMessage = null;
        try
        {
            var result = await _groupService.UnarchiveAsync(_groupId);
            if (result.IsSuccess && Group is not null)
            {
                Group = Group with { IsArchived = false };
                SuccessMessage = I18n.T("Группа возвращена из архива.");
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Ошибка разархивации");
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
}

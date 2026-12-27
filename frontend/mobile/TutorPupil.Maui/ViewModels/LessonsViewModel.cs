using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class LessonsViewModel : BaseListViewModel<LessonDto>
{
    private readonly ILessonService _lessonService;

    public ICommand LoadLessonsCommand => new AsyncRelayCommand(LoadLessonsAsync);

    public LessonsViewModel(ILessonService lessonService)
    {
        _lessonService = lessonService;
        Title = I18n.T("Мои уроки");
    }

    public async Task LoadLessonsAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _lessonService.GetAllAsync();
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<LessonDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить уроки");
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
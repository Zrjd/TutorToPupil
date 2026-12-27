using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class DictionaryViewModel : BaseListViewModel<DictionaryEntryDto>
{
    private readonly IDictionaryService _dictionaryService;

    public ICommand LoadDictionaryCommand => new AsyncRelayCommand(LoadDictionaryAsync);
    public ICommand CreateEntryCommand => new AsyncRelayCommand(() => Shell.Current.GoToAsync("dictionarydetail"));

    public string? SourceLanguage { get; set; }
    public string? TargetLanguage { get; set; }
    public string? Query { get; set; }
    public bool IncludeArchived { get; set; }

    public DictionaryViewModel(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
        Title = I18n.T("Словарь");
    }

    public async Task LoadDictionaryAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _dictionaryService.GetAsync(
                SourceLanguage, TargetLanguage, Query, IncludeArchived);
            if (result.IsSuccess && result.Value is not null)
                Items = new ObservableCollection<DictionaryEntryDto>(result.Value);
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить словарь");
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
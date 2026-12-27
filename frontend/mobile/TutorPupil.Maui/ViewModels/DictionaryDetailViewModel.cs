using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class DictionaryDetailViewModel : BaseViewModel
{
    private readonly IDictionaryService _dictionaryService;
    private int? _entryId;

    public string SourceLanguage { get; set; } = string.Empty;
    public string TargetLanguage { get; set; } = string.Empty;
    public string Word { get; set; } = string.Empty;
    public string Translation { get; set; } = string.Empty;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SaveCommand => new AsyncRelayCommand(SaveAsync);
    public ICommand ArchiveCommand => new AsyncRelayCommand(ArchiveAsync);
    public ICommand UnarchiveCommand => new AsyncRelayCommand(UnarchiveAsync);

    public DictionaryDetailViewModel(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
        Title = I18n.T("Словарная запись");
    }

    public void SetEntryId(int? id) => _entryId = id;

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (_entryId.HasValue)
            {
                // Load existing - would need GetById endpoint, not available yet
                Title = I18n.T("Редактирование записи");
            }
            else
            {
                Title = I18n.T("Новая запись");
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

    private async Task SaveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _dictionaryService.CreateAsync(
                new CreateDictionaryEntryRequest(SourceLanguage, TargetLanguage, Word, Translation, null, null));

            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? I18n.T("Не удалось сохранить запись");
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
        if (!_entryId.HasValue) return;
        IsBusy = true;
        try
        {
            var result = await _dictionaryService.ArchiveAsync(_entryId.Value);
            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? I18n.T("Ошибка архивации");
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
        if (!_entryId.HasValue) return;
        IsBusy = true;
        try
        {
            var result = await _dictionaryService.UnarchiveAsync(_entryId.Value);
            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? I18n.T("Ошибка разархивации");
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
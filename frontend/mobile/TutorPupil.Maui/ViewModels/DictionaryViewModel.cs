using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class DictionaryViewModel : BaseListViewModel<DictionaryEntryDto>
{
    private readonly IDictionaryService _dictionaryService;
    private string _selectedSourceLanguage = I18n.T("Все языки");
    private string _selectedTargetLanguage = I18n.T("Все языки");
    private string _selectedScope;

    public ICommand LoadDictionaryCommand => new AsyncRelayCommand(LoadDictionaryAsync);
    public ICommand CreateEntryCommand => new AsyncRelayCommand(() => Shell.Current.GoToAsync("dictionarydetail"));
    public ICommand OpenEntryCommand => new AsyncRelayCommand<DictionaryEntryDto>(async entry =>
    {
        if (entry is not null)
        {
            await Shell.Current.GoToAsync($"dictionarydetail?id={entry.Id}");
        }
    });

    public IReadOnlyList<string> LanguageFilters { get; }
    public IReadOnlyList<string> SearchScopes { get; }

    public string? Query { get; set; }
    public bool IncludeArchived { get; set; }

    public string SelectedSourceLanguage
    {
        get => _selectedSourceLanguage;
        set => SetProperty(ref _selectedSourceLanguage, value);
    }

    public string SelectedTargetLanguage
    {
        get => _selectedTargetLanguage;
        set => SetProperty(ref _selectedTargetLanguage, value);
    }

    public string SelectedScope
    {
        get => _selectedScope;
        set => SetProperty(ref _selectedScope, value);
    }

    public DictionaryViewModel(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;

        var allLanguages = I18n.T("Все языки");
        LanguageFilters = new[]
        {
            allLanguages,
            LanguageOptions.EnglishRussian[0].DisplayName,
            LanguageOptions.EnglishRussian[1].DisplayName
        };
        _selectedSourceLanguage = allLanguages;
        _selectedTargetLanguage = allLanguages;

        SearchScopes = new[]
        {
            I18n.T("Везде"),
            I18n.T("Готовые словари"),
            I18n.T("Личный словарь")
        };
        _selectedScope = SearchScopes[0];
        Title = I18n.T("Словарь");
    }

    public async Task LoadDictionaryAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _dictionaryService.GetAsync(
                MapLanguage(SelectedSourceLanguage),
                MapLanguage(SelectedTargetLanguage),
                Query,
                IncludeArchived,
                MapScope(),
                200);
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

    private static string? MapLanguage(string? label)
    {
        if (string.IsNullOrWhiteSpace(label) || label == I18n.T("Все языки"))
        {
            return null;
        }

        return LanguageOptions.EnglishRussian
            .FirstOrDefault(o => o.DisplayName == label)?.Code;
    }

    private string MapScope()
    {
        if (SelectedScope == I18n.T("Готовые словари"))
        {
            return "shared";
        }

        if (SelectedScope == I18n.T("Личный словарь"))
        {
            return "personal";
        }

        return "all";
    }
}

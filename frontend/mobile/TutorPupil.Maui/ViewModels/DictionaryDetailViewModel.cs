using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class DictionaryDetailViewModel : BaseViewModel
{
    private readonly IDictionaryService _dictionaryService;
    private readonly IReadOnlyList<LanguageEntry> _languages;
    private int? _entryId;
    private string? _selectedSourceLanguage;
    private string? _selectedTargetLanguage;
    private string _word = string.Empty;
    private string _translationDraft = string.Empty;

    public string SourceLanguage { get; private set; } = "en";
    public string TargetLanguage { get; private set; } = "ru";
    public IReadOnlyList<string> LanguageLabels { get; }
    public ObservableCollection<TranslationVariantItem> Translations { get; } = new();

    public string? SelectedSourceLanguage
    {
        get => _selectedSourceLanguage;
        set
        {
            if (SetProperty(ref _selectedSourceLanguage, value))
            {
                SourceLanguage = MapLanguage(value) ?? SourceLanguage;
            }
        }
    }

    public string? SelectedTargetLanguage
    {
        get => _selectedTargetLanguage;
        set
        {
            if (SetProperty(ref _selectedTargetLanguage, value))
            {
                TargetLanguage = MapLanguage(value) ?? TargetLanguage;
            }
        }
    }

    public string Word
    {
        get => _word;
        set => SetProperty(ref _word, value ?? string.Empty);
    }

    public string TranslationDraft
    {
        get => _translationDraft;
        set => SetProperty(ref _translationDraft, value ?? string.Empty);
    }

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SaveCommand => new AsyncRelayCommand(SaveAsync);
    public ICommand AddTranslationCommand => new Command(AddTranslation);
    public ICommand ArchiveCommand => new AsyncRelayCommand(ArchiveAsync);
    public ICommand UnarchiveCommand => new AsyncRelayCommand(UnarchiveAsync);

    public DictionaryDetailViewModel(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
        _languages = LanguageOptions.EnglishRussian
            .Select(o => new LanguageEntry(o.Code, o.DisplayName))
            .ToList();
        LanguageLabels = _languages.Select(l => l.Label).ToList();
        _selectedSourceLanguage = _languages.FirstOrDefault(l => l.Code == "en")?.Label;
        _selectedTargetLanguage = _languages.FirstOrDefault(l => l.Code == "ru")?.Label;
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
                Title = I18n.T("Редактирование записи");
                var result = await _dictionaryService.GetByIdAsync(_entryId.Value);
                if (!result.IsSuccess || result.Value is null)
                {
                    ErrorMessage = result.Detail ?? I18n.T("Словарная запись не найдена");
                    return;
                }

                var entry = result.Value;
                Word = entry.Word;
                SourceLanguage = entry.SourceLanguage;
                TargetLanguage = entry.TargetLanguage;
                _selectedSourceLanguage = _languages.FirstOrDefault(l => l.Code == entry.SourceLanguage)?.Label;
                _selectedTargetLanguage = _languages.FirstOrDefault(l => l.Code == entry.TargetLanguage)?.Label;
                OnPropertyChanged(nameof(SelectedSourceLanguage));
                OnPropertyChanged(nameof(SelectedTargetLanguage));

                Translations.Clear();
                foreach (var translation in entry.Translations)
                {
                    AddVariant(translation);
                }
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

    private string? MapLanguage(string? label) =>
        _languages.FirstOrDefault(l => l.Label == label)?.Code;

    private void AddTranslation()
    {
        var trimmed = TranslationDraft.Trim();
        TranslationDraft = string.Empty;
        if (trimmed.Length == 0 || trimmed.Length > 200 || Translations.Count >= 20)
        {
            return;
        }

        AddVariant(trimmed);
    }

    private void AddVariant(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0 || trimmed.Length > 200 || Translations.Count >= 20)
        {
            return;
        }

        if (Translations.Any(t => string.Equals(t.Text, trimmed, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var variant = new TranslationVariantItem(trimmed);
        variant.RemoveCommand = new Command(() => Translations.Remove(variant));
        Translations.Add(variant);
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var translations = Translations.Select(t => t.Text).ToList();
            var result = _entryId.HasValue
                ? await _dictionaryService.UpdateAsync(
                    _entryId.Value,
                    new UpdateDictionaryEntryRequest(
                        SourceLanguage,
                        TargetLanguage,
                        Word,
                        translations,
                        null,
                        null))
                : await _dictionaryService.CreateAsync(
                    new CreateDictionaryEntryRequest(
                        SourceLanguage,
                        TargetLanguage,
                        Word,
                        translations,
                        null,
                        null));

            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Не удалось сохранить запись"));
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

    private sealed record LanguageEntry(string Code, string Label);
}

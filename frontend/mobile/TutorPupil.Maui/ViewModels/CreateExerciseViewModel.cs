using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class CreateExerciseViewModel : BaseViewModel
{
    private readonly IExerciseService _exerciseService;
    private readonly IMediaFileService _mediaFileService;
    private readonly IDictionaryService _dictionaryService;
    private readonly IReadOnlyList<DirectionChoice> _allDirections;
    private int? _editExerciseId;
    private string _exerciseType = "Vocabulary";
    private string _exerciseTitle = string.Empty;
    private string? _sourceLanguage = "en";
    private string? _targetLanguage = "ru";
    private int _step = 1;
    private string _directionFilter = string.Empty;
    private string? _selectedDirection;
    private string _dictionaryQuery = string.Empty;
    private string _selectedSearchScope;
    private bool _isSearching;
    private bool _hasSearched;

    public ObservableCollection<VocabularyItemEditor> VocabularyItems { get; } = new();
    public ObservableCollection<GapFillItemEditor> GapFillItems { get; } = new();
    public ObservableCollection<SentenceBuildItemEditor> SentenceBuildItems { get; } = new();
    public ObservableCollection<string> DirectionOptions { get; } = new();
    public ObservableCollection<DictionarySearchResult> SearchResults { get; } = new();

    public IReadOnlyList<string> SearchScopes { get; }

    public string ExerciseType
    {
        get => _exerciseType;
        set
        {
            if (SetProperty(ref _exerciseType, value))
            {
                OnPropertyChanged(nameof(IsVocabulary));
                OnPropertyChanged(nameof(IsGapFill));
                OnPropertyChanged(nameof(IsSentenceBuild));
                OnPropertyChanged(nameof(ShowVocabularyStep1));
                OnPropertyChanged(nameof(ShowVocabularyStep2));
                OnPropertyChanged(nameof(IsStep1));
                OnPropertyChanged(nameof(IsStep2));
                OnPropertyChanged(nameof(ShowSaveButton));
            }
        }
    }

    public string ExerciseTitle
    {
        get => _exerciseTitle;
        set => SetProperty(ref _exerciseTitle, value);
    }

    public string? SourceLanguage
    {
        get => _sourceLanguage;
        set => SetProperty(ref _sourceLanguage, value);
    }

    public string? TargetLanguage
    {
        get => _targetLanguage;
        set => SetProperty(ref _targetLanguage, value);
    }

    public int Step
    {
        get => _step;
        private set
        {
            if (SetProperty(ref _step, value))
            {
                OnPropertyChanged(nameof(IsStep1));
                OnPropertyChanged(nameof(IsStep2));
                OnPropertyChanged(nameof(ShowVocabularyStep1));
                OnPropertyChanged(nameof(ShowVocabularyStep2));
                OnPropertyChanged(nameof(ShowSaveButton));
            }
        }
    }

    public bool IsStep1 => Step == 1;
    public bool IsStep2 => Step == 2;
    public bool IsVocabulary => ExerciseType == "Vocabulary";
    public bool IsGapFill => ExerciseType == "GapFill";
    public bool IsSentenceBuild => ExerciseType == "SentenceBuild";
    public bool ShowVocabularyStep1 => IsVocabulary && IsStep1;
    public bool ShowVocabularyStep2 => IsVocabulary && IsStep2;
    public bool ShowSaveButton => !IsVocabulary || IsStep2;

    public string DirectionFilter
    {
        get => _directionFilter;
        set
        {
            if (SetProperty(ref _directionFilter, value ?? string.Empty))
            {
                RefreshDirectionOptions();
            }
        }
    }

    public string? SelectedDirection
    {
        get => _selectedDirection;
        set
        {
            if (SetProperty(ref _selectedDirection, value))
            {
                ApplySelectedDirection(value);
            }
        }
    }

    public string? CurrentDirectionText
    {
        get
        {
            var match = _allDirections.FirstOrDefault(d => d.Source == SourceLanguage && d.Target == TargetLanguage);
            return match?.Label;
        }
    }

    public string DictionaryQuery
    {
        get => _dictionaryQuery;
        set => SetProperty(ref _dictionaryQuery, value ?? string.Empty);
    }

    public string SelectedSearchScope
    {
        get => _selectedSearchScope;
        set => SetProperty(ref _selectedSearchScope, value);
    }

    public bool IsSearching
    {
        get => _isSearching;
        private set => SetProperty(ref _isSearching, value);
    }

    public bool HasSearched
    {
        get => _hasSearched;
        private set
        {
            if (SetProperty(ref _hasSearched, value))
            {
                OnPropertyChanged(nameof(ShowNoSearchResults));
            }
        }
    }

    public bool HasSearchResults => SearchResults.Count > 0;
    public bool ShowNoSearchResults => HasSearched && SearchResults.Count == 0;

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SaveCommand => new AsyncRelayCommand(SaveAsync);
    public ICommand NextStepCommand => new Command(NextStep);
    public ICommand PreviousStepCommand => new Command(PreviousStep);
    public ICommand SearchDictionaryCommand => new AsyncRelayCommand(SearchDictionaryAsync);
    public ICommand AddVocabularyItemCommand => new Command(AddVocabularyItem);
    public ICommand AddGapFillItemCommand => new Command(AddGapFillItem);
    public ICommand AddSentenceBuildItemCommand => new Command(AddSentenceBuildItem);

    public CreateExerciseViewModel(
        IExerciseService exerciseService,
        IMediaFileService mediaFileService,
        IDictionaryService dictionaryService)
    {
        _exerciseService = exerciseService;
        _mediaFileService = mediaFileService;
        _dictionaryService = dictionaryService;
        _allDirections = BuildDirections();
        SearchScopes = new[]
        {
            I18n.T("Везде"),
            I18n.T("Готовые словари"),
            I18n.T("Личный словарь")
        };
        _selectedSearchScope = SearchScopes[0];
        RefreshDirectionOptions();
        SelectDirectionForLanguages();
        Title = I18n.T("Создание упражнения");
    }

    public void SetExerciseType(string type) => ExerciseType = type;

    public void SetEditExercise(int id) => _editExerciseId = id;

    public async Task LoadAsync()
    {
        if (!_editExerciseId.HasValue)
        {
            Title = I18n.T("Создание упражнения");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetByIdAsync(_editExerciseId.Value);
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить упражнение");
                return;
            }

            Title = I18n.T("Редактирование упражнения");
            var detail = result.Value;
            ExerciseTitle = detail.Exercise.Title;
            ExerciseType = detail.Exercise.Type;
            SourceLanguage = detail.Exercise.SourceLanguage;
            TargetLanguage = detail.Exercise.TargetLanguage;
            SelectDirectionForLanguages();

            VocabularyItems.Clear();
            GapFillItems.Clear();
            SentenceBuildItems.Clear();

            if (detail.VocabularyItems is not null)
            {
                foreach (var item in detail.VocabularyItems.OrderBy(i => i.Order))
                {
                    var imageUrl = string.IsNullOrWhiteSpace(item.ImageUrl) ? item.ExternalImageUrl : item.ImageUrl;
                    var resolvedImageUrl = _mediaFileService.ResolveImageUrl(imageUrl);
                    VocabularyItems.Add(CreateVocabularyEditor(
                        item.Id, item.Word, item.Translations,
                        item.ImageMediaFileId, item.ExternalImageUrl, resolvedImageUrl));
                }
            }

            if (detail.GapFillItems is not null)
            {
                var blanks = detail.GapFillBlanks ?? Array.Empty<GapFillBlankDto>();
                foreach (var item in detail.GapFillItems.OrderBy(i => i.Order))
                {
                    var editor = CreateGapFillEditor(item.Id, item.Text);
                    editor.DistractorsText = ParseAnswers(item.Distractors);
                    foreach (var blank in blanks.Where(b => b.ItemId == item.Id).OrderBy(b => b.Position))
                        editor.Blanks.Add(CreateBlankEditor(editor, ParseAnswers(blank.AcceptedAnswers)));
                    GapFillItems.Add(editor);
                }
            }

            if (detail.SentenceBuildItems is not null)
            {
                var words = detail.SentenceBuildWords ?? Array.Empty<SentenceBuildWordDto>();
                foreach (var item in detail.SentenceBuildItems.OrderBy(i => i.Order))
                {
                    var editor = CreateSentenceBuildEditor(item.Id, item.Translation, words);
                    editor.RemoveCommand = new Command(() => SentenceBuildItems.Remove(editor));
                    SentenceBuildItems.Add(editor);
                }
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

    private void NextStep()
    {
        if (IsVocabulary && IsStep1)
        {
            if (!IsSupportedDirection(SourceLanguage, TargetLanguage))
            {
                SourceLanguage = "en";
                TargetLanguage = "ru";
                SelectDirectionForLanguages();
            }

            Step = 2;
        }
    }

    private void PreviousStep()
    {
        if (IsVocabulary)
        {
            Step = 1;
        }
    }

    private async Task SearchDictionaryAsync()
    {
        if (IsSearching)
        {
            return;
        }

        IsSearching = true;
        ErrorMessage = null;
        try
        {
            var result = await _dictionaryService.GetAsync(
                SourceLanguage, TargetLanguage, DictionaryQuery, false, CurrentScope(), 30);
            SearchResults.Clear();
            if (result.IsSuccess && result.Value is not null)
            {
                foreach (var entry in result.Value)
                {
                    SearchResults.Add(new DictionarySearchResult(entry, AddFromDictionary));
                }
            }
            else
            {
                ErrorMessage = ResultFormatting.Format(result, I18n.T("Ошибка поиска"));
            }

            HasSearched = true;
            OnPropertyChanged(nameof(HasSearchResults));
            OnPropertyChanged(nameof(ShowNoSearchResults));
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsSearching = false;
        }
    }

    private string CurrentScope()
    {
        if (SelectedSearchScope == I18n.T("Готовые словари"))
        {
            return "shared";
        }

        if (SelectedSearchScope == I18n.T("Личный словарь"))
        {
            return "personal";
        }

        return "all";
    }

    private void AddFromDictionary(DictionaryEntryDto entry)
    {
        var preview = _mediaFileService.ResolveImageUrl(entry.ExternalImageUrl);
        VocabularyItems.Add(CreateVocabularyEditor(
            null, entry.Word, entry.Translations,
            entry.ImageMediaFileId, entry.ExternalImageUrl, preview));
    }

    private static IReadOnlyList<DirectionChoice> BuildDirections()
    {
        var en = LanguageOptions.EnglishRussian.First(o => o.Code == "en");
        var ru = LanguageOptions.EnglishRussian.First(o => o.Code == "ru");

        DirectionChoice Make(LanguageOptions.Option source, LanguageOptions.Option target)
        {
            var label = $"{source.DisplayName} → {target.DisplayName}";
            var search = $"{source.Code} {source.Name} {I18n.T(source.Name)} {target.Code} {target.Name} {I18n.T(target.Name)} {label}";
            return new DirectionChoice(source.Code, target.Code, label, search);
        }

        return new[] { Make(en, ru), Make(ru, en) };
    }

    private void RefreshDirectionOptions()
    {
        var term = _directionFilter.Trim();
        var matches = _allDirections
            .Where(d => term.Length == 0 || d.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase))
            .ToList();

        DirectionOptions.Clear();
        foreach (var match in matches)
        {
            DirectionOptions.Add(match.Label);
        }

        if (_selectedDirection is not null && DirectionOptions.Contains(_selectedDirection))
        {
            return;
        }

        SelectedDirection = DirectionOptions.FirstOrDefault();
    }

    private void SelectDirectionForLanguages()
    {
        var match = _allDirections.FirstOrDefault(d =>
            d.Source == SourceLanguage && d.Target == TargetLanguage);
        if (match is null)
        {
            SourceLanguage = "en";
            TargetLanguage = "ru";
            match = _allDirections[0];
        }

        _selectedDirection = match.Label;
        OnPropertyChanged(nameof(SelectedDirection));
        OnPropertyChanged(nameof(CurrentDirectionText));
    }

    private void ApplySelectedDirection(string? label)
    {
        var match = _allDirections.FirstOrDefault(d => d.Label == label);
        if (match is null)
        {
            return;
        }

        SourceLanguage = match.Source;
        TargetLanguage = match.Target;
        OnPropertyChanged(nameof(CurrentDirectionText));
    }

    private static bool IsSupportedDirection(string? source, string? target) =>
        (source == "en" && target == "ru") || (source == "ru" && target == "en");

    private GapFillItemEditor CreateGapFillEditor(int id, string text)
    {
        var editor = new GapFillItemEditor(id) { Text = text };
        editor.RemoveCommand = new Command(() => GapFillItems.Remove(editor));
        editor.AddBlankCommand = new Command(() => editor.Blanks.Add(CreateBlankEditor(editor, string.Empty)));
        return editor;
    }

    private GapFillBlankEditor CreateBlankEditor(GapFillItemEditor parent, string answers)
    {
        var blank = new GapFillBlankEditor { AnswersText = answers };
        blank.RemoveCommand = new Command(() => parent.Blanks.Remove(blank));
        return blank;
    }

    private SentenceBuildItemEditor CreateSentenceBuildEditor(int id, string translation, IReadOnlyList<SentenceBuildWordDto>? words)
    {
        var ordered = words?
            .Where(w => w.ItemId == id)
            .OrderBy(w => w.AnswerPosition ?? int.MaxValue)
            .ThenBy(w => w.BankOrder)
            .Select(w => w.Word);

        var editor = new SentenceBuildItemEditor(id)
        {
            Translation = translation,
            WordsText = ordered is null ? string.Empty : string.Join(" ", ordered)
        };
        editor.RemoveCommand = new Command(() => SentenceBuildItems.Remove(editor));
        return editor;
    }

    private static string ParseAnswers(string json)
    {
        try
        {
            var answers = System.Text.Json.JsonSerializer.Deserialize<string[]>(json);
            return answers is null ? string.Empty : string.Join("; ", answers);
        }
        catch
        {
            return json;
        }
    }

    private VocabularyItemEditor CreateVocabularyEditor(
        int? id,
        string word = "",
        IReadOnlyList<string>? translations = null,
        int? imageMediaFileId = null,
        string? externalImageUrl = null,
        string? resolvedImageUrl = null)
    {
        var editor = new VocabularyItemEditor(id)
        {
            Word = word,
            ImageMediaFileId = imageMediaFileId,
            ExternalImageUrl = externalImageUrl
        };
        if (translations is not null)
        {
            foreach (var translation in translations)
            {
                editor.AddTranslationValue(translation);
            }
        }

        if (!string.IsNullOrWhiteSpace(resolvedImageUrl))
        {
            editor.ImageUrl = resolvedImageUrl;
        }

        editor.RemoveCommand = new Command(() => VocabularyItems.Remove(editor));
        editor.PickImageCommand = new AsyncRelayCommand(() => PickImageAsync(editor));
        editor.RemoveImageCommand = new Command(() => ClearImage(editor));
        return editor;
    }

    private void AddVocabularyItem()
    {
        VocabularyItems.Add(CreateVocabularyEditor(null));
    }

    private void AddGapFillItem()
    {
        var editor = CreateGapFillEditor(0, string.Empty);
        editor.Blanks.Add(CreateBlankEditor(editor, string.Empty));
        GapFillItems.Add(editor);
    }

    private void AddSentenceBuildItem()
    {
        SentenceBuildItems.Add(CreateSentenceBuildEditor(0, string.Empty, null));
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (string.IsNullOrWhiteSpace(ExerciseTitle))
            {
                ErrorMessage = I18n.T("Укажите название упражнения");
                return;
            }

            if (VocabularyItems.Any(i => i.IsUploadingImage))
            {
                ErrorMessage = I18n.T("Дождитесь окончания загрузки изображения.");
                return;
            }

            ServiceResult<ExerciseDto> result = _editExerciseId.HasValue
                ? await UpdateAsync(_editExerciseId.Value)
                : await CreateAsync();

            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = FormatResultError(result, I18n.T("Не удалось сохранить упражнение"));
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

    private Task<ServiceResult<ExerciseDto>> CreateAsync() => ExerciseType switch
    {
        "Vocabulary" => _exerciseService.CreateVocabularyAsync(BuildVocabularyRequest()),
        "GapFill" => _exerciseService.CreateGapFillAsync(BuildGapFillRequest()),
        "SentenceBuild" => _exerciseService.CreateSentenceBuildAsync(BuildSentenceBuildRequest()),
        _ => throw new InvalidOperationException("Unknown exercise type")
    };

    private Task<ServiceResult<ExerciseDto>> UpdateAsync(int id) => ExerciseType switch
    {
        "Vocabulary" => _exerciseService.UpdateVocabularyAsync(id, BuildVocabularyRequest()),
        "GapFill" => _exerciseService.UpdateGapFillAsync(id, BuildGapFillRequest()),
        "SentenceBuild" => _exerciseService.UpdateSentenceBuildAsync(id, BuildSentenceBuildRequest()),
        _ => throw new InvalidOperationException("Unknown exercise type")
    };

    private static readonly FilePickerFileType ImageFileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
    {
        { DevicePlatform.Android, new[] { "image/jpeg", "image/png", "image/webp" } },
        { DevicePlatform.iOS, new[] { "public.jpeg", "public.png", "org.webmproject.webp" } },
        { DevicePlatform.WinUI, new[] { ".jpg", ".jpeg", ".png", ".webp" } }
    });

    private async Task PickImageAsync(VocabularyItemEditor editor)
    {
        if (editor.IsUploadingImage)
        {
            return;
        }

        editor.ImageError = null;
        try
        {
            var file = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = I18n.T("Выберите картинку JPEG, PNG или WebP до 100 КБ"),
                FileTypes = ImageFileTypes
            });
            if (file is null)
            {
                return;
            }

            editor.IsUploadingImage = true;
            await using var stream = await file.OpenReadAsync();
            if (stream.CanSeek && stream.Length > 100 * 1024)
            {
                editor.ImageError = I18n.T("Размер файла не должен превышать 100 КБ.");
                return;
            }

            var result = await _mediaFileService.UploadImageAsync(stream, file.FileName, file.ContentType);
            if (result.IsSuccess && result.Value is not null)
            {
                editor.ImageMediaFileId = result.Value.Id;
                editor.ExternalImageUrl = null;
                editor.ImageUrl = result.Value.ImageUrl;
                editor.ImageError = null;
            }
            else
            {
                editor.ImageError = FormatResultError(result, I18n.T("Не удалось загрузить картинку."));
            }
        }
        catch (Exception ex)
        {
            editor.ImageError = ex.Message;
        }
        finally
        {
            editor.IsUploadingImage = false;
        }
    }

    private static void ClearImage(VocabularyItemEditor editor)
    {
        editor.ImageMediaFileId = null;
        editor.ExternalImageUrl = null;
        editor.ImageUrl = null;
        editor.ImageError = null;
    }

    private static string FormatResultError<T>(ServiceResult<T> result, string fallback)
    {
        var validationErrors = result.Errors?
            .SelectMany(e => e.Value)
            .Where(m => !string.IsNullOrWhiteSpace(m))
            .Distinct()
            .ToList();
        return validationErrors is { Count: > 0 }
            ? string.Join(" ", validationErrors)
            : result.Detail ?? fallback;
    }

    private CreateVocabularyExerciseRequest BuildVocabularyRequest() => new()
    {
        Title = ExerciseTitle,
        SourceLanguage = SourceLanguage,
        TargetLanguage = TargetLanguage,
        Items = VocabularyItems
            .Select(i => new CreateVocabularyItemRequest
            {
                Word = i.Word,
                Translations = i.Translations.Select(t => t.Text).ToList(),
                ImageMediaFileId = i.ImageMediaFileId,
                ExternalImageUrl = string.IsNullOrWhiteSpace(i.ExternalImageUrl)
                    ? null
                    : i.ExternalImageUrl.Trim()
            })
            .ToList()
    };

    private CreateGapFillExerciseRequest BuildGapFillRequest() => new(
        ExerciseTitle,
        GapFillItems
            .Select(i => new CreateGapFillItemRequest(
                i.Text,
                i.Blanks
                    .Select(b => new CreateGapFillBlankRequest(
                        b.AnswersText
                            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            .ToList()))
                    .ToList(),
                i.DistractorsText
                    .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .ToList()))
            .ToList());

    private CreateSentenceBuildExerciseRequest BuildSentenceBuildRequest() => new(
        ExerciseTitle,
        SentenceBuildItems
            .Select(i => new CreateSentenceBuildItemRequest(
                i.Translation,
                i.WordsText
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Select((word, position) => new CreateSentenceBuildWordRequest(word, position + 1))
                    .ToList()))
            .ToList());

    public sealed record DirectionChoice(string Source, string Target, string Label, string SearchText);
}

/// <summary>Результат поиска словаря для выбора в упражнение.</summary>
public sealed class DictionarySearchResult
{
    public DictionarySearchResult(DictionaryEntryDto entry, Action<DictionaryEntryDto> add)
    {
        Entry = entry;
        AddCommand = new Command(() => add(entry));
    }

    public DictionaryEntryDto Entry { get; }
    public string Word => Entry.Word;
    public string TranslationsText => Entry.TranslationsText;
    public bool IsShared => Entry.IsShared;
    public string SourceBadge => IsShared ? I18n.T("Готовый словарь") : I18n.T("Личный словарь");
    public ICommand AddCommand { get; }
}

public sealed class VocabularyItemEditor : BaseViewModel
{
    private string _word = string.Empty;
    private string _translationDraft = string.Empty;
    private int? _imageMediaFileId;
    private string? _externalImageUrl;
    private string? _imageUrl;
    private string? _imageError;
    private bool _isUploadingImage;

    public VocabularyItemEditor(int? id)
    {
        Id = id;
        AddTranslationCommand = new Command(AddTranslation);
    }

    public int? Id { get; }
    public string Word { get => _word; set => SetProperty(ref _word, value); }

    public string TranslationDraft
    {
        get => _translationDraft;
        set => SetProperty(ref _translationDraft, value ?? string.Empty);
    }

    public ObservableCollection<TranslationVariantItem> Translations { get; } = new();

    public ICommand AddTranslationCommand { get; }

    public void AddTranslation()
    {
        AddTranslationValue(TranslationDraft);
        TranslationDraft = string.Empty;
    }

    public void AddTranslationValue(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > 200 || Translations.Count >= 20)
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

    public int? ImageMediaFileId
    {
        get => _imageMediaFileId;
        set => SetProperty(ref _imageMediaFileId, value);
    }

    public string? ExternalImageUrl
    {
        get => _externalImageUrl;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (!SetProperty(ref _externalImageUrl, normalized))
            {
                return;
            }

            if (normalized is not null)
            {
                ImageMediaFileId = null;
                ImageUrl = IsHttpUrl(normalized) ? normalized : null;
            }
            else
            {
                ImageUrl = null;
            }
        }
    }

    public string? ImageUrl
    {
        get => _imageUrl;
        set
        {
            if (SetProperty(ref _imageUrl, value))
            {
                OnPropertyChanged(nameof(ImageSource));
                OnPropertyChanged(nameof(HasImage));
            }
        }
    }

    public ImageSource? ImageSource =>
        !string.IsNullOrWhiteSpace(_imageUrl) && IsHttpUrl(_imageUrl)
            ? ImageSource.FromUri(new Uri(_imageUrl))
            : null;

    public bool HasImage => ImageSource is not null;

    public string? ImageError
    {
        get => _imageError;
        set => SetProperty(ref _imageError, value);
    }

    public bool IsUploadingImage
    {
        get => _isUploadingImage;
        set => SetProperty(ref _isUploadingImage, value);
    }

    public ICommand? RemoveCommand { get; set; }
    public ICommand? PickImageCommand { get; set; }
    public ICommand? RemoveImageCommand { get; set; }

    private static bool IsHttpUrl(string? url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}

/// <summary>Один вариант перевода в редакторе меток.</summary>
public sealed class TranslationVariantItem : BaseViewModel
{
    public TranslationVariantItem(string text) => Text = text;

    public string Text { get; }
    public ICommand? RemoveCommand { get; set; }
}

public sealed class GapFillItemEditor : BaseViewModel
{
    private string _text = string.Empty;
    private string _distractorsText = string.Empty;

    public GapFillItemEditor(int id) => Id = id;

    public int Id { get; }
    public string Text { get => _text; set => SetProperty(ref _text, value); }

    /// <summary>Extra bank words typed as one line separated by semicolons.</summary>
    public string DistractorsText
    {
        get => _distractorsText;
        set => SetProperty(ref _distractorsText, value);
    }

    public ObservableCollection<GapFillBlankEditor> Blanks { get; } = new();
    public ICommand? RemoveCommand { get; set; }
    public ICommand? AddBlankCommand { get; set; }
}

public sealed class GapFillBlankEditor : BaseViewModel
{
    private string _answersText = string.Empty;

    public string AnswersText { get => _answersText; set => SetProperty(ref _answersText, value); }
    public ICommand? RemoveCommand { get; set; }
}

public sealed class SentenceBuildItemEditor : BaseViewModel
{
    private string _translation = string.Empty;
    private string _wordsText = string.Empty;

    public SentenceBuildItemEditor(int id) => Id = id;

    public int Id { get; }
    public string Translation { get => _translation; set => SetProperty(ref _translation, value); }

    /// <summary>Слова в правильном порядке, разделённые пробелом.</summary>
    public string WordsText { get => _wordsText; set => SetProperty(ref _wordsText, value); }
    public ICommand? RemoveCommand { get; set; }
}

using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class CreateExerciseViewModel : BaseViewModel
{
    private readonly IExerciseService _exerciseService;
    private int? _editExerciseId;
    private string _exerciseType = "Vocabulary";
    private string _exerciseTitle = string.Empty;
    private string? _sourceLanguage;
    private string? _targetLanguage;

    public ObservableCollection<VocabularyItemEditor> VocabularyItems { get; } = new();
    public ObservableCollection<GapFillItemEditor> GapFillItems { get; } = new();
    public ObservableCollection<SentenceBuildItemEditor> SentenceBuildItems { get; } = new();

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

    public bool IsVocabulary => ExerciseType == "Vocabulary";
    public bool IsGapFill => ExerciseType == "GapFill";
    public bool IsSentenceBuild => ExerciseType == "SentenceBuild";

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SaveCommand => new AsyncRelayCommand(SaveAsync);
    public ICommand AddVocabularyItemCommand => new Command(AddVocabularyItem);
    public ICommand AddGapFillItemCommand => new Command(AddGapFillItem);
    public ICommand AddSentenceBuildItemCommand => new Command(AddSentenceBuildItem);

    public CreateExerciseViewModel(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "Создание упражнения";
    }

    public void SetExerciseType(string type) => ExerciseType = type;

    public void SetEditExercise(int id) => _editExerciseId = id;

    public async Task LoadAsync()
    {
        if (!_editExerciseId.HasValue)
        {
            Title = "Создание упражнения";
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetByIdAsync(_editExerciseId.Value);
            if (!result.IsSuccess || result.Value is null)
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить упражнение";
                return;
            }

            Title = "Редактирование упражнения";
            var detail = result.Value;
            ExerciseTitle = detail.Exercise.Title;
            ExerciseType = detail.Exercise.Type;
            SourceLanguage = detail.Exercise.SourceLanguage;
            TargetLanguage = detail.Exercise.TargetLanguage;

            VocabularyItems.Clear();
            GapFillItems.Clear();
            SentenceBuildItems.Clear();

            if (detail.VocabularyItems is not null)
            {
                foreach (var item in detail.VocabularyItems.OrderBy(i => i.Order))
                {
                    var editor = new VocabularyItemEditor(item.Id) { Word = item.Word, Translation = item.Translation };
                    editor.RemoveCommand = new Command(() => VocabularyItems.Remove(editor));
                    VocabularyItems.Add(editor);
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

    private void AddVocabularyItem()
    {
        var editor = new VocabularyItemEditor(null);
        editor.RemoveCommand = new Command(() => VocabularyItems.Remove(editor));
        VocabularyItems.Add(editor);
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
                ErrorMessage = "Укажите название упражнения";
                return;
            }

            ServiceResult<ExerciseDto> result = _editExerciseId.HasValue
                ? await UpdateAsync(_editExerciseId.Value)
                : await CreateAsync();

            if (result.IsSuccess)
                await Shell.Current.GoToAsync("..");
            else
                ErrorMessage = result.Detail ?? "Не удалось сохранить упражнение";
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

    private CreateVocabularyExerciseRequest BuildVocabularyRequest() => new()
    {
        Title = ExerciseTitle,
        SourceLanguage = SourceLanguage,
        TargetLanguage = TargetLanguage,
        Items = VocabularyItems
            .Select(i => new CreateVocabularyItemRequest { Word = i.Word, Translation = i.Translation })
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
}

public sealed class VocabularyItemEditor : BaseViewModel
{
    private string _word = string.Empty;
    private string _translation = string.Empty;

    public VocabularyItemEditor(int? id) => Id = id;

    public int? Id { get; }
    public string Word { get => _word; set => SetProperty(ref _word, value); }
    public string Translation { get => _translation; set => SetProperty(ref _translation, value); }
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

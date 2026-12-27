using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class AssignmentDetailViewModel : BaseViewModel
{
    private readonly IPupilExerciseService _exerciseService;
    private readonly IMediaFileService _mediaFileService;
    private int _assignmentId;

    public PupilAssignmentDetailDto? Detail { get; private set; }
    public ExerciseDto? Exercise => Detail?.Exercise.Exercise;
    public string? ExerciseType => Exercise?.Type;
    public string? ExerciseTitle => Exercise?.Title;

    public ObservableCollection<VocabularyAnswerItem> VocabularyAnswers { get; } = new();
    public ObservableCollection<GapFillSentenceItem> GapFillSentences { get; } = new();
    public ObservableCollection<SentenceBuildAnswerItem> SentenceBuildAnswers { get; } = new();
    public ObservableCollection<AnswerBreakdownItem> ResultAnswers { get; } = new();

    private string? _resultSummary;
    public string? ResultSummary
    {
        get => _resultSummary;
        private set
        {
            if (SetProperty(ref _resultSummary, value))
                OnPropertyChanged(nameof(HasResult));
        }
    }

    public bool HasResult => !string.IsNullOrWhiteSpace(ResultSummary);

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
    public ICommand OpenSubmissionsCommand => new AsyncRelayCommand(OpenSubmissionsAsync);

    public AssignmentDetailViewModel(
        IPupilExerciseService exerciseService,
        IMediaFileService mediaFileService)
    {
        _exerciseService = exerciseService;
        _mediaFileService = mediaFileService;
        Title = I18n.T("Задание");
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadAsync()
    {
        if (_assignmentId <= 0)
        {
            ErrorMessage = I18n.T("Не удалось определить задание");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetAssignmentAsync(_assignmentId);
            if (result.IsSuccess && result.Value is not null)
            {
                Detail = result.Value;
                Title = ExerciseTitle ?? I18n.T("Задание");
                OnPropertyChanged(nameof(Exercise));
                OnPropertyChanged(nameof(ExerciseType));
                OnPropertyChanged(nameof(ExerciseTitle));
                PopulateExerciseContent();
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить задание");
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

    private void PopulateExerciseContent()
    {
        VocabularyAnswers.Clear();
        GapFillSentences.Clear();
        SentenceBuildAnswers.Clear();

        if (Detail is null || Exercise is null) return;

        switch (Exercise.Type)
        {
            case "Vocabulary":
                if (Detail.Exercise.VocabularyItems is not null)
                    foreach (var item in Detail.Exercise.VocabularyItems.OrderBy(i => i.Order))
                        VocabularyAnswers.Add(new VocabularyAnswerItem(item, _mediaFileService));
                break;

            case "GapFill":
                if (Detail.Exercise.GapFillItems is not null)
                {
                    var blanks = Detail.Exercise.GapFillBlanks ?? Array.Empty<GapFillBlankDto>();
                    foreach (var item in Detail.Exercise.GapFillItems.OrderBy(i => i.Order))
                    {
                        GapFillSentences.Add(new GapFillSentenceItem(
                            item,
                            blanks.Where(b => b.ItemId == item.Id)));
                    }
                }
                break;

            case "SentenceBuild":
                if (Detail.Exercise.SentenceBuildItems is not null)
                {
                    var words = Detail.Exercise.SentenceBuildWords ?? Array.Empty<SentenceBuildWordDto>();
                    foreach (var item in Detail.Exercise.SentenceBuildItems.OrderBy(i => i.Order))
                        SentenceBuildAnswers.Add(new SentenceBuildAnswerItem(
                            item,
                            words.Where(w => w.ItemId == item.Id).OrderBy(w => w.BankOrder)));
                }
                break;
        }
    }

    private async Task SubmitAsync()
    {
        if (Exercise is null)
        {
            ErrorMessage = I18n.T("Сначала загрузите задание");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            SubmissionResultDto? submission = null;

            switch (Exercise.Type)
            {
                case "Vocabulary":
                {
                    var answers = VocabularyAnswers
                        .Select(a => new VocabularyAnswer(a.Item.Id, a.Answer ?? string.Empty))
                        .ToList();
                    var result = await _exerciseService.SubmitVocabularyAsync(_assignmentId, new SubmitVocabularyRequest(answers));
                    if (result.IsSuccess) submission = result.Value;
                    else ErrorMessage = result.Detail ?? I18n.T("Ошибка отправки");
                    break;
                }

                case "GapFill":
                {
                    var answers = GapFillSentences
                        .SelectMany(sentence => sentence.Slots)
                        .Select(slot => new GapFillAnswer(slot.Blank.Id, slot.SelectedWord?.Text ?? string.Empty))
                        .ToList();
                    var result = await _exerciseService.SubmitGapFillAsync(_assignmentId, new SubmitGapFillRequest(answers));
                    if (result.IsSuccess) submission = result.Value;
                    else ErrorMessage = result.Detail ?? I18n.T("Ошибка отправки");
                    break;
                }

                case "SentenceBuild":
                {
                    var answers = SentenceBuildAnswers
                        .Select(a => new SentenceBuildAnswer(a.Item.Id, a.SelectedWordIds))
                        .ToList();
                    var result = await _exerciseService.SubmitSentenceBuildAsync(_assignmentId, new SubmitSentenceBuildRequest(answers));
                    if (result.IsSuccess) submission = result.Value;
                    else ErrorMessage = result.Detail ?? I18n.T("Ошибка отправки");
                    break;
                }
            }

            if (submission is not null)
            {
                ShowResult(submission);
                await Shell.Current.DisplayAlert(
                    I18n.T("Результат"),
                    ResultSummary ?? string.Empty,
                    I18n.T("ОК"));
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

    private void ShowResult(SubmissionResultDto submission)
    {
        ResultAnswers.Clear();
        foreach (var answer in submission.Answers)
            ResultAnswers.Add(new AnswerBreakdownItem(answer));
        ResultSummary = I18n.Format("Оценка: {0}/{1} · попытка №{2}", submission.Submission.Score, submission.Submission.MaxScore, submission.Submission.AttemptNumber);
    }

    private Task OpenSubmissionsAsync() =>
        Shell.Current.GoToAsync($"submissions?assignmentId={_assignmentId}");
}

/// <summary>Предложение с пропусками: слоты и общий банк слов.</summary>
public sealed class GapFillSentenceItem : BaseViewModel
{
    private GapFillWordItem? _selectedWord;

    public GapFillSentenceItem(GapFillItemDto item, IEnumerable<GapFillBlankDto> blanks)
    {
        Item = item;
        foreach (var blank in blanks.OrderBy(b => b.Position))
            Slots.Add(new GapFillSlotItem(blank, this));

        BuildParts();
        BuildBank();
    }

    public GapFillItemDto Item { get; }
    public string Text => Item.Text;
    public ObservableCollection<GapFillSlotItem> Slots { get; } = new();
    public ObservableCollection<GapFillWordItem> Words { get; } = new();
    public ObservableCollection<GapFillPart> Parts { get; } = new();

    public GapFillWordItem? SelectedWord
    {
        get => _selectedWord;
        private set => SetProperty(ref _selectedWord, value);
    }

    public void ToggleWord(GapFillWordItem word)
    {
        if (word.IsUsed)
        {
            return;
        }

        if (SelectedWord == word)
        {
            Select(null);
            return;
        }

        Select(word);
    }

    public void TapSlot(GapFillSlotItem slot)
    {
        if (slot.HasWord)
        {
            slot.Clear();
            Select(null);
            return;
        }

        if (SelectedWord is null)
        {
            return;
        }

        slot.Assign(SelectedWord);
        Select(null);
    }

    /// <summary>Assigns a dragged word and clears the tap selection.</summary>
    public void DropWord(GapFillSlotItem slot, GapFillWordItem word)
    {
        slot.Assign(word);
        Select(null);
    }

    /// <summary>Returns a word to the bank after it was dropped on the bank area.</summary>
    public void ReturnWord(GapFillWordItem word)
    {
        foreach (var slot in Slots)
        {
            if (ReferenceEquals(slot.SelectedWord, word))
            {
                slot.Clear();
            }
        }
    }

    private void Select(GapFillWordItem? word)
    {
        if (SelectedWord is not null)
        {
            SelectedWord.IsSelected = false;
        }

        SelectedWord = word;

        if (word is not null)
        {
            word.IsSelected = true;
        }
    }

    private void BuildParts()
    {
        Parts.Clear();
        var segments = Text.Split("___", StringSplitOptions.None);
        var markers = segments.Length - 1;

        for (var i = 0; i < segments.Length; i++)
        {
            if (segments[i].Length > 0)
            {
                Parts.Add(new GapFillPart(segments[i], null));
            }

            if (i < markers && i < Slots.Count)
            {
                Parts.Add(new GapFillPart(string.Empty, Slots[i]));
            }
        }

        for (var i = markers; i < Slots.Count; i++)
        {
            Parts.Add(new GapFillPart(string.Empty, Slots[i]));
        }
    }

    private void BuildBank()
    {
        var words = new List<string>();

        foreach (var slot in Slots)
        {
            var correct = ParseWords(slot.Blank.AcceptedAnswers).FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(correct))
            {
                words.Add(correct);
            }
        }

        words.AddRange(ParseWords(Item.Distractors).Where(word => !string.IsNullOrWhiteSpace(word)));

        // Fisher-Yates so correct words and distractors are mixed.
        for (var i = words.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (words[i], words[j]) = (words[j], words[i]);
        }

        foreach (var word in words)
        {
            Words.Add(new GapFillWordItem(word.Trim(), this));
        }
    }

    private static string[] ParseWords(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        try
        {
            return System.Text.Json.JsonSerializer.Deserialize<string[]>(json) ?? Array.Empty<string>();
        }
        catch (System.Text.Json.JsonException)
        {
            return json.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
    }
}

/// <summary>Кусок предложения: текст или слот для слова.</summary>
public sealed class GapFillPart
{
    public GapFillPart(string text, GapFillSlotItem? slot)
    {
        Text = text;
        Slot = slot;
    }

    public string Text { get; }
    public GapFillSlotItem? Slot { get; }
    public bool IsText => Slot is null;
    public bool IsSlot => Slot is not null;
}

/// <summary>Слот пропуска в предложении.</summary>
public sealed class GapFillSlotItem : BaseViewModel
{
    private GapFillWordItem? _selectedWord;

    public GapFillSlotItem(GapFillBlankDto blank, GapFillSentenceItem sentence)
    {
        Blank = blank;
        Sentence = sentence;
        TapCommand = new Command(() => sentence.TapSlot(this));
    }

    public GapFillBlankDto Blank { get; }
    public GapFillSentenceItem Sentence { get; }
    public ICommand TapCommand { get; }

    public GapFillWordItem? SelectedWord
    {
        get => _selectedWord;
        private set
        {
            if (SetProperty(ref _selectedWord, value))
            {
                OnPropertyChanged(nameof(HasWord));
                OnPropertyChanged(nameof(DisplayText));
            }
        }
    }

    public bool HasWord => _selectedWord is not null;
    public string DisplayText => _selectedWord?.Text ?? "____";

    public void Assign(GapFillWordItem word)
    {
        if (SelectedWord is not null && !ReferenceEquals(SelectedWord, word))
        {
            SelectedWord.IsUsed = false;
        }

        word.IsUsed = true;
        SelectedWord = word;
    }

    public void Clear()
    {
        if (SelectedWord is not null)
        {
            SelectedWord.IsUsed = false;
        }

        SelectedWord = null;
    }
}

/// <summary>Слово в банке предложения.</summary>
public sealed class GapFillWordItem : BaseViewModel
{
    private bool _isUsed;
    private bool _isSelected;

    public GapFillWordItem(string text, GapFillSentenceItem sentence)
    {
        Text = text;
        Sentence = sentence;
        TapCommand = new Command(() => sentence.ToggleWord(this));
    }

    public string Text { get; }
    public GapFillSentenceItem Sentence { get; }
    public ICommand TapCommand { get; }

    public bool IsUsed
    {
        get => _isUsed;
        set => SetProperty(ref _isUsed, value);
    }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

/// <summary>Ответ ученика на элемент словарного упражнения.</summary>
public sealed class VocabularyAnswerItem : BaseViewModel
{
    private string _answer = string.Empty;

    public VocabularyAnswerItem(VocabularyItemDto item, IMediaFileService mediaFileService)
    {
        Item = item;
        var imageUrl = mediaFileService.ResolveImageUrl(item.ImageUrl);
        if (!string.IsNullOrWhiteSpace(imageUrl)
            && Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            ImageSource = ImageSource.FromUri(uri);
        }
    }

    public VocabularyItemDto Item { get; }
    public string Word => Item.Word;
    public ImageSource? ImageSource { get; }
    public bool HasImage => ImageSource is not null;

    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }
}

/// <summary>Предложение для сборки и его банк слов.</summary>
public sealed class SentenceBuildAnswerItem : BaseViewModel
{
    public SentenceBuildAnswerItem(SentenceBuildItemDto item, IEnumerable<SentenceBuildWordDto> words)
    {
        Item = item;
        foreach (var word in words)
        {
            Words.Add(new SentenceBuildWordItem(word, this));
        }
    }

    public SentenceBuildItemDto Item { get; }
    public string Translation => Item.Translation;
    public ObservableCollection<SentenceBuildWordItem> Words { get; } = new();

    public ICommand ClearCommand => new Command(ClearSelection);

    public string SelectedText =>
        string.Join(" ", Words.Where(w => w.IsSelected).OrderBy(w => w.SelectionOrder).Select(w => w.Word.Word));

    public List<int> SelectedWordIds =>
        Words.Where(w => w.IsSelected)
            .OrderBy(w => w.SelectionOrder)
            .Select(w => w.Word.Id)
            .ToList();

    internal void Toggle(SentenceBuildWordItem word)
    {
        if (word.IsSelected)
        {
            word.IsSelected = false;
            word.SelectionOrder = 0;
        }
        else
        {
            word.IsSelected = true;
            // Continue after the highest order still in use, so deselecting a
            // middle word and picking it again never reuses an order number.
            word.SelectionOrder = Words
                .Where(w => w.IsSelected)
                .Select(w => w.SelectionOrder)
                .DefaultIfEmpty(0)
                .Max() + 1;
        }

        OnPropertyChanged(nameof(SelectedText));
    }

    private void ClearSelection()
    {
        foreach (var word in Words)
        {
            word.IsSelected = false;
            word.SelectionOrder = 0;
        }

        OnPropertyChanged(nameof(SelectedText));
    }
}

/// <summary>Слово из банка в предложении для сборки.</summary>
public sealed class SentenceBuildWordItem : BaseViewModel
{
    private bool _isSelected;

    public SentenceBuildWordItem(SentenceBuildWordDto word, SentenceBuildAnswerItem parent)
    {
        Word = word;
        ToggleCommand = new Command(() => parent.Toggle(this));
    }

    public SentenceBuildWordDto Word { get; }
    public string Display => Word.Word;
    public ICommand ToggleCommand { get; }
    public int SelectionOrder { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class AssignmentDetailViewModel : BaseViewModel
{
    private readonly IPupilExerciseService _exerciseService;
    private int _assignmentId;

    public PupilAssignmentDetailDto? Detail { get; private set; }
    public ExerciseDto? Exercise => Detail?.Exercise.Exercise;
    public string? ExerciseType => Exercise?.Type;
    public string? ExerciseTitle => Exercise?.Title;

    public ObservableCollection<VocabularyAnswerItem> VocabularyAnswers { get; } = new();
    public ObservableCollection<GapFillAnswerItem> GapFillAnswers { get; } = new();
    public ObservableCollection<SentenceBuildAnswerItem> SentenceBuildAnswers { get; } = new();

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);
    public ICommand OpenSubmissionsCommand => new AsyncRelayCommand(OpenSubmissionsAsync);

    public AssignmentDetailViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "Задание";
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadAsync()
    {
        if (_assignmentId <= 0)
        {
            ErrorMessage = "Не удалось определить задание";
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
                Title = ExerciseTitle ?? "Задание";
                OnPropertyChanged(nameof(Exercise));
                OnPropertyChanged(nameof(ExerciseType));
                OnPropertyChanged(nameof(ExerciseTitle));
                PopulateExerciseContent();
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить задание";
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
        GapFillAnswers.Clear();
        SentenceBuildAnswers.Clear();

        if (Detail is null || Exercise is null) return;

        switch (Exercise.Type)
        {
            case "Vocabulary":
                if (Detail.Exercise.VocabularyItems is not null)
                    foreach (var item in Detail.Exercise.VocabularyItems.OrderBy(i => i.Order))
                        VocabularyAnswers.Add(new VocabularyAnswerItem(item));
                break;

            case "GapFill":
                if (Detail.Exercise.GapFillBlanks is not null)
                {
                    var items = (Detail.Exercise.GapFillItems ?? Array.Empty<GapFillItemDto>())
                        .OrderBy(i => i.Order)
                        .ToDictionary(i => i.Id);
                    foreach (var blank in Detail.Exercise.GapFillBlanks
                                 .OrderBy(b => items.TryGetValue(b.ItemId, out var item) ? item.Order : int.MaxValue)
                                 .ThenBy(b => b.Position))
                    {
                        GapFillAnswers.Add(new GapFillAnswerItem(
                            blank,
                            items.TryGetValue(blank.ItemId, out var sentence) ? sentence.Text : string.Empty));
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
            ErrorMessage = "Сначала загрузите задание";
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
                    else ErrorMessage = result.Detail ?? "Ошибка отправки";
                    break;
                }

                case "GapFill":
                {
                    var answers = GapFillAnswers
                        .Select(a => new GapFillAnswer(a.Blank.Id, a.Answer ?? string.Empty))
                        .ToList();
                    var result = await _exerciseService.SubmitGapFillAsync(_assignmentId, new SubmitGapFillRequest(answers));
                    if (result.IsSuccess) submission = result.Value;
                    else ErrorMessage = result.Detail ?? "Ошибка отправки";
                    break;
                }

                case "SentenceBuild":
                {
                    var answers = SentenceBuildAnswers
                        .Select(a => new SentenceBuildAnswer(a.Item.Id, a.SelectedWordIds))
                        .ToList();
                    var result = await _exerciseService.SubmitSentenceBuildAsync(_assignmentId, new SubmitSentenceBuildRequest(answers));
                    if (result.IsSuccess) submission = result.Value;
                    else ErrorMessage = result.Detail ?? "Ошибка отправки";
                    break;
                }
            }

            if (submission is not null)
            {
                await ShowResultAsync(submission);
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

    private static Task ShowResultAsync(SubmissionResultDto submission) =>
        Shell.Current.DisplayAlert(
            "Результат",
            $"Оценка: {submission.Submission.Score}/{submission.Submission.MaxScore}",
            "ОК");

    private Task OpenSubmissionsAsync() =>
        Shell.Current.GoToAsync($"submissions?assignmentId={_assignmentId}");
}

/// <summary>Ответ ученика на элемент словарного упражнения.</summary>
public sealed class VocabularyAnswerItem : BaseViewModel
{
    private string _answer = string.Empty;

    public VocabularyAnswerItem(VocabularyItemDto item) => Item = item;

    public VocabularyItemDto Item { get; }
    public string Word => Item.Word;

    public string Answer
    {
        get => _answer;
        set => SetProperty(ref _answer, value);
    }
}

/// <summary>Ответ ученика на один пропуск.</summary>
public sealed class GapFillAnswerItem : BaseViewModel
{
    private string _answer = string.Empty;

    public GapFillAnswerItem(GapFillBlankDto blank, string sentenceText)
    {
        Blank = blank;
        SentenceText = sentenceText;
    }

    public GapFillBlankDto Blank { get; }
    public string SentenceText { get; }
    public string Caption => $"Пропуск {Blank.Position}";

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

using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class TestExerciseViewModel : BaseViewModel
{
    private readonly IExerciseService _exerciseService;
    private readonly IMediaFileService _mediaFileService;
    private int _exerciseId;

    public ExerciseDetailDto? Detail { get; private set; }
    public ExerciseDto? Exercise => Detail?.Exercise;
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
    public ICommand TestCommand => new AsyncRelayCommand(TestAsync);

    public TestExerciseViewModel(
        IExerciseService exerciseService,
        IMediaFileService mediaFileService)
    {
        _exerciseService = exerciseService;
        _mediaFileService = mediaFileService;
        Title = I18n.T("Тест упражнения");
    }

    public void SetExerciseId(int id) => _exerciseId = id;

    public async Task LoadAsync()
    {
        if (_exerciseId <= 0)
        {
            ErrorMessage = I18n.T("Не удалось определить упражнение");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetByIdAsync(_exerciseId);
            if (!result.IsSuccess)
                result = await _exerciseService.GetPublicDetailAsync(_exerciseId);

            if (result.IsSuccess && result.Value is not null)
            {
                Detail = result.Value;
                Title = ExerciseTitle ?? I18n.T("Тест упражнения");
                OnPropertyChanged(nameof(Exercise));
                OnPropertyChanged(nameof(ExerciseType));
                OnPropertyChanged(nameof(ExerciseTitle));
                PopulateExerciseContent();
            }
            else
            {
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить упражнение");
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
                if (Detail.VocabularyItems is not null)
                    foreach (var item in Detail.VocabularyItems.OrderBy(i => i.Order))
                        VocabularyAnswers.Add(new VocabularyAnswerItem(item, _mediaFileService));
                break;

            case "GapFill":
                if (Detail.GapFillItems is not null)
                {
                    var blanks = Detail.GapFillBlanks ?? Array.Empty<GapFillBlankDto>();
                    foreach (var item in Detail.GapFillItems.OrderBy(i => i.Order))
                    {
                        GapFillSentences.Add(new GapFillSentenceItem(
                            item,
                            blanks.Where(b => b.ItemId == item.Id)));
                    }
                }
                break;

            case "SentenceBuild":
                if (Detail.SentenceBuildItems is not null)
                {
                    var words = Detail.SentenceBuildWords ?? Array.Empty<SentenceBuildWordDto>();
                    foreach (var item in Detail.SentenceBuildItems.OrderBy(i => i.Order))
                        SentenceBuildAnswers.Add(new SentenceBuildAnswerItem(
                            item,
                            words.Where(w => w.ItemId == item.Id).OrderBy(w => w.BankOrder)));
                }
                break;
        }
    }

    private async Task TestAsync()
    {
        if (Exercise is null)
        {
            ErrorMessage = I18n.T("Сначала загрузите упражнение");
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        ResultSummary = null;
        ResultAnswers.Clear();
        try
        {
            ExerciseTestResultDto? result = null;

            switch (Exercise.Type)
            {
                case "Vocabulary":
                {
                    var answers = VocabularyAnswers
                        .Select(a => new VocabularyAnswer(a.Item.Id, a.Answer ?? string.Empty))
                        .ToList();
                    var response = await _exerciseService.TestVocabularyAsync(
                        _exerciseId, new SubmitVocabularyRequest(answers));
                    if (response.IsSuccess) result = response.Value;
                    else ErrorMessage = response.Detail ?? I18n.T("Ошибка проверки");
                    break;
                }

                case "GapFill":
                {
                    var answers = GapFillSentences
                        .SelectMany(sentence => sentence.Slots)
                        .Select(slot => new GapFillAnswer(slot.Blank.Id, slot.SelectedWord?.Text ?? string.Empty))
                        .ToList();
                    var response = await _exerciseService.TestGapFillAsync(
                        _exerciseId, new SubmitGapFillRequest(answers));
                    if (response.IsSuccess) result = response.Value;
                    else ErrorMessage = response.Detail ?? I18n.T("Ошибка проверки");
                    break;
                }

                case "SentenceBuild":
                {
                    var answers = SentenceBuildAnswers
                        .Select(a => new SentenceBuildAnswer(a.Item.Id, a.SelectedWordIds))
                        .ToList();
                    var response = await _exerciseService.TestSentenceBuildAsync(
                        _exerciseId, new SubmitSentenceBuildRequest(answers));
                    if (response.IsSuccess) result = response.Value;
                    else ErrorMessage = response.Detail ?? I18n.T("Ошибка проверки");
                    break;
                }
            }

            if (result is not null)
                ShowResult(result);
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

    private void ShowResult(ExerciseTestResultDto result)
    {
        ResultAnswers.Clear();
        foreach (var answer in result.Answers)
            ResultAnswers.Add(new AnswerBreakdownItem(answer));
        ResultSummary = I18n.Format("Результат: {0}/{1}", result.Score, result.MaxScore);
    }
}

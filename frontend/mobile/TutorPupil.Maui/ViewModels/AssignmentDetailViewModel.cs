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

    public ObservableCollection<VocabularyItemDto> VocabularyItems { get; } = new();
    public ObservableCollection<GapFillItemDto> GapFillItems { get; } = new();
    public ObservableCollection<GapFillBlankDto> GapFillBlanks { get; } = new();
    public ObservableCollection<SentenceBuildItemDto> SentenceBuildItems { get; } = new();
    public ObservableCollection<SentenceBuildWordDto> SentenceBuildWords { get; } = new();

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand SubmitCommand => new AsyncRelayCommand(SubmitAsync);

    public AssignmentDetailViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "Задание";
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetAssignmentAsync(_assignmentId);
            if (result.IsSuccess && result.Value is not null)
            {
                Detail = result.Value;
                Title = ExerciseTitle ?? "Задание";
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
        VocabularyItems.Clear();
        GapFillItems.Clear();
        GapFillBlanks.Clear();
        SentenceBuildItems.Clear();
        SentenceBuildWords.Clear();

        if (Exercise is null) return;

        switch (Exercise.Type)
        {
            case "Vocabulary":
                if (Detail!.Exercise.VocabularyItems is not null)
                    foreach (var item in Detail.Exercise.VocabularyItems)
                        VocabularyItems.Add(item);
                break;
            case "GapFill":
                if (Detail!.Exercise.GapFillItems is not null)
                    foreach (var item in Detail.Exercise.GapFillItems)
                        GapFillItems.Add(item);
                if (Detail.Exercise.GapFillBlanks is not null)
                    foreach (var blank in Detail.Exercise.GapFillBlanks)
                        GapFillBlanks.Add(blank);
                break;
            case "SentenceBuild":
                if (Detail!.Exercise.SentenceBuildItems is not null)
                    foreach (var item in Detail.Exercise.SentenceBuildItems)
                        SentenceBuildItems.Add(item);
                if (Detail.Exercise.SentenceBuildWords is not null)
                    foreach (var word in Detail.Exercise.SentenceBuildWords)
                        SentenceBuildWords.Add(word);
                break;
        }
    }

    private async Task SubmitAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (Exercise is null) return;

            switch (Exercise.Type)
            {
                case "Vocabulary":
                    var vocabAnswers = new List<VocabularyAnswer>();
                    foreach (var item in VocabularyItems)
                        vocabAnswers.Add(new VocabularyAnswer(item.Id, ""));
                    var vocabResult = await _exerciseService.SubmitVocabularyAsync(_assignmentId,
                        new SubmitVocabularyRequest(vocabAnswers));
                    if (vocabResult.IsSuccess)
                        await Shell.Current.DisplayAlert("Результат",
                            $"Оценка: {vocabResult.Value?.Submission.Score}/{vocabResult.Value?.Submission.MaxScore}", "ОК");
                    else
                        ErrorMessage = vocabResult.Detail ?? "Ошибка отправки";
                    break;
                case "GapFill":
                    var gapAnswers = new List<GapFillAnswer>();
                    foreach (var blank in GapFillBlanks)
                        gapAnswers.Add(new GapFillAnswer(blank.Id, ""));
                    var gapResult = await _exerciseService.SubmitGapFillAsync(_assignmentId,
                        new SubmitGapFillRequest(gapAnswers));
                    if (gapResult.IsSuccess)
                        await Shell.Current.DisplayAlert("Результат",
                            $"Оценка: {gapResult.Value?.Submission.Score}/{gapResult.Value?.Submission.MaxScore}", "ОК");
                    else
                        ErrorMessage = gapResult.Detail ?? "Ошибка отправки";
                    break;
                case "SentenceBuild":
                    var sbAnswers = new List<SentenceBuildAnswer>();
                    foreach (var item in SentenceBuildItems)
                        sbAnswers.Add(new SentenceBuildAnswer(item.Id, new List<int>()));
                    var sbResult = await _exerciseService.SubmitSentenceBuildAsync(_assignmentId,
                        new SubmitSentenceBuildRequest(sbAnswers));
                    if (sbResult.IsSuccess)
                        await Shell.Current.DisplayAlert("Результат",
                            $"Оценка: {sbResult.Value?.Submission.Score}/{sbResult.Value?.Submission.MaxScore}", "ОК");
                    else
                        ErrorMessage = sbResult.Detail ?? "Ошибка отправки";
                    break;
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
}
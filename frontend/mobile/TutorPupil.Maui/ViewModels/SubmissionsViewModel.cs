using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class SubmissionsViewModel : BaseListViewModel<SubmissionHistoryItem>
{
    private readonly IPupilExerciseService _exerciseService;
    private int _assignmentId;

    public ICommand LoadSubmissionsCommand => new AsyncRelayCommand(LoadSubmissionsAsync);

    public SubmissionsViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = "История попыток";
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadSubmissionsAsync()
    {
        if (_assignmentId <= 0)
        {
            ErrorMessage = "Не указан идентификатор задания";
            Items = new ObservableCollection<SubmissionHistoryItem>();
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetSubmissionsAsync(_assignmentId);
            if (result.IsSuccess && result.Value is not null)
            {
                Items = new ObservableCollection<SubmissionHistoryItem>(
                    result.Value.Select(s => new SubmissionHistoryItem(s)));
            }
            else
            {
                ErrorMessage = result.Detail ?? "Не удалось загрузить попытки";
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

/// <summary>Попытка в истории: номер, время, статус и разбор ответов.</summary>
public sealed class SubmissionHistoryItem
{
    public SubmissionHistoryItem(SubmissionResultDto result)
    {
        Submission = result.Submission;
        IsLate = result.IsLate;
        Answers = new ObservableCollection<AnswerBreakdownItem>(
            result.Answers.Select(a => new AnswerBreakdownItem(a)));
    }

    public SubmissionDto Submission { get; }
    public bool IsLate { get; }
    public ObservableCollection<AnswerBreakdownItem> Answers { get; }

    public string AttemptLabel => $"Попытка №{Submission.AttemptNumber}";
    public string StatusLabel => Submission.Status switch
    {
        "Submitted" => "Сдана",
        "InProgress" => "В процессе",
        _ => Submission.Status
    };
    public string StartedText => $"Начата: {Submission.StartedAt.ToLocalTime():dd.MM.yyyy HH:mm}";
    public string SubmittedText => Submission.SubmittedAt is null
        ? "Сдана: —"
        : $"Сдана: {Submission.SubmittedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}";
    public string LateText => "Сдана после срока";
}

/// <summary>Строка разбора одного ответа.</summary>
public sealed class AnswerBreakdownItem
{
    public AnswerBreakdownItem(AnswerCheckDto answer)
    {
        var given = string.IsNullOrWhiteSpace(answer.Given) ? "—" : answer.Given;
        Display = answer.IsCorrect
            ? $"Вопрос #{answer.TargetId}: {given} — верно"
            : $"Вопрос #{answer.TargetId}: {given} — неверно";
        Color = answer.IsCorrect ? Colors.ForestGreen : Colors.IndianRed;
    }

    public string Display { get; }
    public Color Color { get; }
}

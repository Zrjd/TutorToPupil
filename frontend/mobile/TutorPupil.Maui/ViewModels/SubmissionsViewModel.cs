using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class SubmissionsViewModel : BaseListViewModel<SubmissionHistoryItem>
{
    private readonly IPupilExerciseService _exerciseService;
    private int _assignmentId;

    public ICommand LoadSubmissionsCommand => new AsyncRelayCommand(LoadSubmissionsAsync);

    public SubmissionsViewModel(IPupilExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = I18n.T("История попыток");
    }

    public void SetAssignmentId(int id) => _assignmentId = id;

    public async Task LoadSubmissionsAsync()
    {
        if (_assignmentId <= 0)
        {
            ErrorMessage = I18n.T("Не указан идентификатор задания");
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
                ErrorMessage = result.Detail ?? I18n.T("Не удалось загрузить попытки");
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

    public string AttemptLabel => I18n.Format("Попытка №{0}", Submission.AttemptNumber);
    public string StatusLabel => Submission.Status switch
    {
        "Submitted" => I18n.T("Сдана"),
        "InProgress" => I18n.T("В процессе"),
        _ => Submission.Status
    };
    public string StartedText => I18n.Format("Начата: {0}", Submission.StartedAt.ToLocalTime().ToString("g", I18n.CurrentCulture));
    public string SubmittedText => Submission.SubmittedAt is null
        ? I18n.T("Сдана: —")
        : I18n.Format("Сдана: {0}", Submission.SubmittedAt.Value.ToLocalTime().ToString("g", I18n.CurrentCulture));
    public string LateText => I18n.T("Сдана после срока");
}

/// <summary>Строка разбора одного ответа.</summary>
public sealed class AnswerBreakdownItem
{
    public AnswerBreakdownItem(AnswerCheckDto answer)
    {
        var given = string.IsNullOrWhiteSpace(answer.Given) ? "—" : answer.Given;
        Display = answer.IsCorrect
            ? I18n.Format("Вопрос #{0}: {1} — верно", answer.TargetId, given)
            : I18n.Format("Вопрос #{0}: {1} — неверно", answer.TargetId, given);
        Color = answer.IsCorrect ? Colors.ForestGreen : Colors.IndianRed;
    }

    public string Display { get; }
    public Color Color { get; }
}

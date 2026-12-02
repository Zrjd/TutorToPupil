using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.ViewModels;

public partial class CreateExerciseViewModel : BaseViewModel
{
    private readonly IExerciseService _exerciseService;
    private int? _editExerciseId;

    public string ExerciseType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;

    // Vocabulary
    public ObservableCollection<CreateVocabularyItemRequest> VocabularyItems { get; } = new();
    public string? SourceLanguage { get; set; }
    public string? TargetLanguage { get; set; }

    // GapFill
    public ObservableCollection<CreateGapFillItemRequest> GapFillItems { get; } = new();

    // SentenceBuild
    public ObservableCollection<CreateSentenceBuildItemRequest> SentenceBuildItems { get; } = new();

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
        IsBusy = true;
        Title = _editExerciseId.HasValue ? "Редактирование упражнения" : "Создание упражнения";

        if (_editExerciseId.HasValue)
        {
            // TODO: load existing exercise for editing
        }

        IsBusy = false;
    }

    private void AddVocabularyItem()
    {
        VocabularyItems.Add(new CreateVocabularyItemRequest());
    }

    private void AddGapFillItem()
    {
        GapFillItems.Add(new CreateGapFillItemRequest(string.Empty, new List<CreateGapFillBlankRequest>()));
    }

    private void AddSentenceBuildItem()
    {
        SentenceBuildItems.Add(new CreateSentenceBuildItemRequest(string.Empty, new List<CreateSentenceBuildWordRequest>()));
    }

    private async Task SaveAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            if (_editExerciseId.HasValue)
            {
                // TODO: update
            }
            else
            {
                var result = ExerciseType switch
                {
                    "Vocabulary" => await _exerciseService.CreateVocabularyAsync(
                        new CreateVocabularyExerciseRequest
                        {
                            Title = Title,
                            Items = VocabularyItems.ToList(),
                            SourceLanguage = SourceLanguage,
                            TargetLanguage = TargetLanguage
                        }),
                    "GapFill" => await _exerciseService.CreateGapFillAsync(
                        new CreateGapFillExerciseRequest(Title, GapFillItems.ToList())),
                    "SentenceBuild" => await _exerciseService.CreateSentenceBuildAsync(
                        new CreateSentenceBuildExerciseRequest(Title, SentenceBuildItems.ToList())),
                    _ => throw new InvalidOperationException("Unknown exercise type")
                };

                if (result.IsSuccess)
                    await Shell.Current.GoToAsync("..");
                else
                    ErrorMessage = result.Detail ?? "Не удалось сохранить упражнение";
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
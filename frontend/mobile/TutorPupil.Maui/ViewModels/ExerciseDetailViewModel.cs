using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;
using TutorPupil.Client.Services;
using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.ViewModels;

public partial class ExerciseDetailViewModel : BaseViewModel
{
    private readonly IExerciseService _exerciseService;
    private int _exerciseId;

    private ExerciseDto? _exercise;
    private ExerciseDetailDto? _detail;

    public ExerciseDto? Exercise
    {
        get => _exercise;
        private set => SetProperty(ref _exercise, value);
    }

    public ExerciseDetailDto? Detail
    {
        get => _detail;
        private set => SetProperty(ref _detail, value);
    }

    public ObservableCollection<VocabularyItemDto> VocabularyItems { get; } = new();
    public ObservableCollection<GapFillItemDto> GapFillItems { get; } = new();
    public ObservableCollection<GapFillBlankDto> GapFillBlanks { get; } = new();
    public ObservableCollection<SentenceBuildItemDto> SentenceBuildItems { get; } = new();
    public ObservableCollection<SentenceBuildWordDto> SentenceBuildWords { get; } = new();

    public ICommand LoadCommand => new AsyncRelayCommand(LoadAsync);
    public ICommand EditCommand => new AsyncRelayCommand(EditAsync);
    public ICommand TestCommand => new AsyncRelayCommand(TestAsync);
    public ICommand ArchiveCommand => new AsyncRelayCommand(ArchiveAsync);
    public ICommand UnarchiveCommand => new AsyncRelayCommand(UnarchiveAsync);
    public ICommand PublishCommand => new AsyncRelayCommand(PublishAsync);
    public ICommand UnpublishCommand => new AsyncRelayCommand(UnpublishAsync);

    public ExerciseDetailViewModel(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
        Title = I18n.T("Упражнение");
    }

    public void SetExerciseId(int id) => _exerciseId = id;

    public async Task LoadAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.GetByIdAsync(_exerciseId);
            if (result.IsSuccess && result.Value is not null)
            {
                Detail = result.Value;
                Exercise = Detail.Exercise;
                Title = Exercise?.Title ?? I18n.T("Упражнение");
                PopulateContent();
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

    private void PopulateContent()
    {
        VocabularyItems.Clear();
        GapFillItems.Clear();
        GapFillBlanks.Clear();
        SentenceBuildItems.Clear();
        SentenceBuildWords.Clear();

        if (Detail is null) return;

        switch (Exercise?.Type)
        {
            case "Vocabulary":
                if (Detail.VocabularyItems is not null)
                    foreach (var item in Detail.VocabularyItems)
                        VocabularyItems.Add(item);
                break;
            case "GapFill":
                if (Detail.GapFillItems is not null)
                    foreach (var item in Detail.GapFillItems)
                        GapFillItems.Add(item);
                if (Detail.GapFillBlanks is not null)
                    foreach (var blank in Detail.GapFillBlanks)
                        GapFillBlanks.Add(blank);
                break;
            case "SentenceBuild":
                if (Detail.SentenceBuildItems is not null)
                    foreach (var item in Detail.SentenceBuildItems)
                        SentenceBuildItems.Add(item);
                if (Detail.SentenceBuildWords is not null)
                    foreach (var word in Detail.SentenceBuildWords)
                        SentenceBuildWords.Add(word);
                break;
        }
    }

    private async Task EditAsync()
    {
        if (Exercise is null) return;
        await Shell.Current.GoToAsync($"createexercise?id={Exercise.Id}&type={Exercise.Type}");
    }

    private async Task TestAsync()
    {
        if (_exerciseId <= 0) return;
        await Shell.Current.GoToAsync($"testexercise?id={_exerciseId}");
    }

    private async Task ArchiveAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _exerciseService.ArchiveAsync(_exerciseId);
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
        IsBusy = true;
        try
        {
            var result = await _exerciseService.UnarchiveAsync(_exerciseId);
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

    private async Task PublishAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.PublishAsync(_exerciseId);
            if (result.IsSuccess)
                await LoadAsync();
            else
                ErrorMessage = result.Detail ?? I18n.T("Ошибка публикации");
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

    private async Task UnpublishAsync()
    {
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _exerciseService.UnpublishAsync(_exerciseId);
            if (result.IsSuccess)
                await LoadAsync();
            else
                ErrorMessage = result.Detail ?? I18n.T("Ошибка снятия с публикации");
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
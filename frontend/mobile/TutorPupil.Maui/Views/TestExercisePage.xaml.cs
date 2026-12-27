using TutorPupil.Maui.ViewModels;

namespace TutorPupil.Maui.Views;

public partial class TestExercisePage : ContentPage, IQueryAttributable
{
    private int _exerciseId;
    private GapFillWordItem? _draggedWord;

    public TestExercisePage()
    {
        InitializeComponent();
        BindingContext = MauiProgram.Services.GetRequiredService<TestExerciseViewModel>();
    }

    private void OnWordDragStarting(object? sender, DragStartingEventArgs e)
    {
        if (sender is Element { BindingContext: GapFillWordItem word } chip)
        {
            _draggedWord = word;
            e.Data.Text = word.Text;
        }
    }

    private void OnSlotDrop(object? sender, DropEventArgs e)
    {
        var word = TakeDraggedWord();
        if (word is null || word.IsUsed)
        {
            return;
        }

        if (sender is Element { BindingContext: GapFillPart { Slot: not null } part })
        {
            part.Slot.Sentence.DropWord(part.Slot, word);
        }
    }

    private void OnBankDrop(object? sender, DropEventArgs e)
    {
        var word = TakeDraggedWord();
        if (word is null)
        {
            return;
        }

        if (sender is Element { BindingContext: GapFillSentenceItem sentence })
        {
            sentence.ReturnWord(word);
        }
    }

    private GapFillWordItem? TakeDraggedWord()
    {
        var word = _draggedWord;
        _draggedWord = null;
        return word;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("id", out var raw) && int.TryParse(Convert.ToString(raw), out var id))
        {
            _exerciseId = id;
        }
    }

    protected override async void OnNavigatedTo(NavigatedToEventArgs args)
    {
        base.OnNavigatedTo(args);
        if (BindingContext is not TestExerciseViewModel vm) return;

        vm.SetExerciseId(_exerciseId);
        await vm.LoadAsync();
    }
}

using TutorPupil.Client.Services;
using TutorPupil.Maui.Drawing;

namespace TutorPupil.Maui.Controls;

/// <summary>Анимированный плюшевый котёнок состояния заданий для MAUI.</summary>
public sealed class KittenView : GraphicsView
{
    public static readonly BindableProperty MoodProperty = BindableProperty.Create(
        nameof(Mood),
        typeof(AssignmentKittenMood),
        typeof(KittenView),
        AssignmentKittenMood.Sleeping,
        propertyChanged: OnMoodChanged);

    private readonly KittenDrawable _drawable = new();
    private IDispatcherTimer? _timer;
    private float _phase;

    public AssignmentKittenMood Mood
    {
        get => (AssignmentKittenMood)GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    public KittenView()
    {
        Drawable = _drawable;
        WidthRequest = 54;
        HeightRequest = 44;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
    }

    protected override void OnHandlerChanged()
    {
        base.OnHandlerChanged();
        if (Handler is null)
        {
            StopTimer();
        }
        else
        {
            StartTimer();
        }
    }

    private static void OnMoodChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is KittenView view)
        {
            view._drawable.Mood = (AssignmentKittenMood)newValue;
            view.Invalidate();
        }
    }

    private void StartTimer()
    {
        if (_timer is not null)
        {
            return;
        }

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(50);
        _timer.Tick += OnTick;
        _timer.Start();
    }

    private void StopTimer()
    {
        if (_timer is null)
        {
            return;
        }

        _timer.Stop();
        _timer.Tick -= OnTick;
        _timer = null;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        _phase += 0.12f;
        if (_phase > 1000f)
        {
            _phase -= 1000f;
        }

        _drawable.Phase = _phase;
        Invalidate();
    }
}

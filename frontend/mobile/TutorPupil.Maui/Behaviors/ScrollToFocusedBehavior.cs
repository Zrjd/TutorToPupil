using System.Diagnostics;
using Microsoft.Maui.Controls;

namespace TutorPupil.Maui.Behaviors;

/// <summary>
/// Прокручивает ближайший родительский <see cref="ScrollView"/> так, чтобы
/// сфокусированный элемент оставался видимым (над открытой клавиатурой).
/// Вешается на каждый <see cref="Entry"/> внутри формы редактирования упражнения.
/// </summary>
public class ScrollToFocusedBehavior : Behavior<View>
{
    private View? _associatedView;

    protected override void OnAttachedTo(View bindable)
    {
        base.OnAttachedTo(bindable);
        _associatedView = bindable;
        bindable.Focused += OnFocused;
    }

    protected override void OnDetachingFrom(View bindable)
    {
        if (_associatedView is not null)
        {
            _associatedView.Focused -= OnFocused;
            _associatedView = null;
        }
        base.OnDetachingFrom(bindable);
    }

    private async void OnFocused(object? sender, FocusEventArgs e)
    {
        if (_associatedView is null) return;

        // Поднимаемся вверх по визуальному дереву, пока не найдём ScrollView.
        var scrollView = FindScrollView(_associatedView);
        if (scrollView is null) return;

        // Небольшая задержка, чтобы макет пересчитался после появления клавиатуры.
        await Task.Delay(50);

        try
        {
            await scrollView.ScrollToAsync(_associatedView, ScrollToPosition.MakeVisible, true);
        }
        catch (Exception ex)
        {
            // ScrollTo может выбросить исключение, если элемент уже удалён из дерева;
            // прокрутка не критична, но ошибку фиксируем в журнале отладки.
            Debug.WriteLine($"ScrollToFocusedBehavior: scroll failed: {ex}");
        }
    }

    private static ScrollView? FindScrollView(View? view)
    {
        while (view is not null)
        {
            if (view is ScrollView scrollView)
                return scrollView;
            view = view.Parent as View;
        }
        return null;
    }
}

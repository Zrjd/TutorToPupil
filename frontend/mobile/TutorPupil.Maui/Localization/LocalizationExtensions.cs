using TutorPupil.Client.Localization;

namespace TutorPupil.Maui.Localization;

/// <summary>Локализует строковый атрибут XAML по русскому исходному тексту.</summary>
[ContentProperty(nameof(Text))]
public sealed class TranslateExtension : IMarkupExtension<string>
{
    public string Text { get; set; } = string.Empty;

    public string ProvideValue(IServiceProvider serviceProvider) => I18n.T(Text);

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}

/// <summary>
/// Локализованная привязка: переводит шаблон <see cref="Format"/> текущим языком
/// и не теряет конвертер (дат, статусов и т. п.).
/// </summary>
[ContentProperty(nameof(Path))]
public sealed class LocBindingExtension : IMarkupExtension<BindingBase>
{
    public string Path { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public IValueConverter? Converter { get; set; }
    public BindingMode Mode { get; set; } = BindingMode.OneWay;
    public object? Source { get; set; }
    public string? StringFormat { get; set; }

    public BindingBase ProvideValue(IServiceProvider serviceProvider)
    {
        var format = !string.IsNullOrEmpty(Format) ? I18n.T(Format) : StringFormat;
        return new Binding(Path, Mode, Converter, null, format)
        {
            Source = Source
        };
    }

    object IMarkupExtension.ProvideValue(IServiceProvider serviceProvider) => ProvideValue(serviceProvider);
}

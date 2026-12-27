namespace TutorPupil.Application.Validators;

/// <summary>Ограничения на загружаемые картинки слов.</summary>
public static class MediaImageRules
{
    /// <summary>Максимальный размер файла: 100 КБ.</summary>
    public const long MaxBytes = 100 * 1024;

    public static readonly string[] AllowedContentTypes =
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    public static bool IsAllowedContentType(string? contentType) =>
        !string.IsNullOrWhiteSpace(contentType)
        && AllowedContentTypes.Contains(contentType.Trim(), StringComparer.OrdinalIgnoreCase);
}

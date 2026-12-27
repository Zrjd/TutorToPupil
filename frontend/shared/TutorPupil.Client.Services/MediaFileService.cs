using System.Net.Http.Headers;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;

namespace TutorPupil.Client.Services;

/// <summary>Загрузка картинок слов и построение URL для их показа.</summary>
public interface IMediaFileService
{
    /// <summary>Загружает картинку JPEG, PNG или WebP до 100 КБ.</summary>
    Task<ServiceResult<MediaFileDto>> UploadImageAsync(
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct = default);

    /// <summary>Преобразует относительный публичный путь API в абсолютный URL.</summary>
    string? ResolveImageUrl(string? imageUrl);
}

public class MediaFileService : ApiClient, IMediaFileService
{
    private readonly string _baseUrl;

    public MediaFileService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public async Task<ServiceResult<MediaFileDto>> UploadImageAsync(
        Stream content,
        string fileName,
        string? contentType,
        CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        form.Add(file, "file", string.IsNullOrWhiteSpace(fileName) ? "image" : fileName);

        var result = await PostMultipartAsync<MediaFileDto>("api/mediafiles", form, ct);
        if (!result.IsSuccess || result.Value is null)
        {
            return result;
        }

        return ServiceResult<MediaFileDto>.Ok(
            result.Value with { ImageUrl = ResolveImageUrl(result.Value.ImageUrl) });
    }

    public string? ResolveImageUrl(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
        {
            return null;
        }

        var trimmed = imageUrl.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var absolute))
        {
            return absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps
                ? absolute.ToString()
                : null;
        }

        if (!trimmed.StartsWith('/'))
        {
            return null;
        }

        return $"{_baseUrl}/{trimmed.TrimStart('/')}";
    }
}

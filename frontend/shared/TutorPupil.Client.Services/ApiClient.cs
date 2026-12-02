using System.Net;
using System.Text.Json;
using TutorPupil.Client.Contracts;

namespace TutorPupil.Client.Services;

public sealed class UnauthorizedEventArgs : EventArgs { }

public abstract class ApiClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public event EventHandler<UnauthorizedEventArgs>? Unauthorized;

    protected ApiClient(HttpClient httpClient, string baseUrl)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    protected void SetToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
        else
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
    }

    protected void ClearToken() => SetToken(null);

    protected async Task<ServiceResult<T>> GetAsync<T>(string path, CancellationToken ct = default)
    {
        using var response = await _httpClient.GetAsync(path, ct);
        return await HandleResponse<T>(response);
    }

    protected async Task<ServiceResult<T>> PostAsync<T>(string path, object? body, CancellationToken ct = default)
    {
        using var content = body is null ? null : new StringContent(
            JsonSerializer.Serialize(body, _jsonOptions),
            System.Text.Encoding.UTF8,
            "application/json");
        using var response = content is null
            ? await _httpClient.PostAsync(path, null, ct)
            : await _httpClient.PostAsync(path, content, ct);
        return await HandleResponse<T>(response);
    }

    protected async Task<ServiceResult<T>> PutAsync<T>(string path, object? body, CancellationToken ct = default)
    {
        using var content = body is null ? null : new StringContent(
            JsonSerializer.Serialize(body, _jsonOptions),
            System.Text.Encoding.UTF8,
            "application/json");
        using var response = content is null
            ? await _httpClient.PutAsync(path, null, ct)
            : await _httpClient.PutAsync(path, content, ct);
        return await HandleResponse<T>(response);
    }

    protected async Task<ServiceResult> DeleteAsync(string path, CancellationToken ct = default)
    {
        using var response = await _httpClient.DeleteAsync(path, ct);
        return await HandleResponse(response);
    }

    protected async Task<ServiceResult> PostNoContentAsync(string path, CancellationToken ct = default)
    {
        using var response = await _httpClient.PostAsync(path, null, ct);
        return await HandleResponse(response);
    }

    private async Task<ServiceResult<T>> HandleResponse<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Unauthorized?.Invoke(this, new UnauthorizedEventArgs());
            return ServiceResult<T>.Fail(ServiceErrorKind.Forbidden, "Требуется авторизация");
        }

        if (response.IsSuccessStatusCode)
        {
            var json = await response.Content.ReadAsStringAsync();
            var value = string.IsNullOrWhiteSpace(json)
                ? default
                : JsonSerializer.Deserialize<T>(json, _jsonOptions);
            return ServiceResult<T>.Ok(value!);
        }

        return await ReadError<T>(response);
    }

    private async Task<ServiceResult> HandleResponse(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Unauthorized?.Invoke(this, new UnauthorizedEventArgs());
            return ServiceResult.Fail(ServiceErrorKind.Forbidden, "Требуется авторизация");
        }

        if (response.IsSuccessStatusCode)
        {
            return ServiceResult.Ok();
        }

        return await ReadError(response);
    }

    private async Task<ServiceResult<T>> ReadError<T>(HttpResponseMessage response)
    {
        var kind = MapStatusCode(response.StatusCode);
        var detail = await ReadProblemDetail(response);
        return ServiceResult<T>.Fail(kind, detail ?? string.Empty);
    }

    private async Task<ServiceResult> ReadError(HttpResponseMessage response)
    {
        var kind = MapStatusCode(response.StatusCode);
        var detail = await ReadProblemDetail(response);
        return ServiceResult.Fail(kind, detail ?? string.Empty);
    }

    private static ServiceErrorKind MapStatusCode(HttpStatusCode status) => status switch
    {
        HttpStatusCode.NotFound => ServiceErrorKind.NotFound,
        HttpStatusCode.Forbidden => ServiceErrorKind.Forbidden,
        HttpStatusCode.Conflict => ServiceErrorKind.Conflict,
        HttpStatusCode.NotImplemented => ServiceErrorKind.NotImplemented,
        _ => ServiceErrorKind.NotImplemented
    };

    private static async Task<string?> ReadProblemDetail(HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return response.ReasonPhrase;

            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("detail", out var detail))
                return detail.GetString();
            if (doc.RootElement.TryGetProperty("title", out var title))
                return title.GetString();
            return response.ReasonPhrase;
        }
        catch
        {
            return response.ReasonPhrase;
        }
    }
}
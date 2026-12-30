using System.Net;
using System.Text.Json;
using TutorPupil.Client.Contracts;
using TutorPupil.Client.Localization;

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

    /// <summary>Признак: токен установлен. Не проверяет срок действия JWT.</summary>
    public bool HasToken { get; private set; }

    protected ApiClient(HttpClient httpClient, string baseUrl)
    {
        _httpClient = httpClient;
        if (_httpClient.BaseAddress is null)
            _httpClient.BaseAddress = new Uri(baseUrl);
    }

    /// <summary>Установить или сбросить bearer-токен для последующих запросов.</summary>
    public void UseToken(string? token) => SetToken(token);

    protected void SetToken(string? token)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            HasToken = false;
            _httpClient.DefaultRequestHeaders.Remove("Authorization");
        }
        else
        {
            HasToken = true;
            _httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        }
    }

    protected void ClearToken() => SetToken(null);

    protected async Task<ServiceResult<T>> GetAsync<T>(string path, CancellationToken ct = default)
    {
        using var request = NewRequest(HttpMethod.Get, path);
        return await SendAsync<T>(request, ct);
    }

    protected async Task<ServiceResult<T>> PostAsync<T>(string path, object? body, CancellationToken ct = default)
    {
        using var content = body is null ? null : new StringContent(
            JsonSerializer.Serialize(body, _jsonOptions),
            System.Text.Encoding.UTF8,
            "application/json");
        using var request = NewRequest(HttpMethod.Post, path, content);
        return await SendAsync<T>(request, ct);
    }

    protected async Task<ServiceResult<T>> PutAsync<T>(string path, object? body, CancellationToken ct = default)
    {
        using var content = body is null ? null : new StringContent(
            JsonSerializer.Serialize(body, _jsonOptions),
            System.Text.Encoding.UTF8,
            "application/json");
        using var request = NewRequest(HttpMethod.Put, path, content);
        return await SendAsync<T>(request, ct);
    }

    protected async Task<ServiceResult> DeleteAsync(string path, CancellationToken ct = default)
    {
        using var request = NewRequest(HttpMethod.Delete, path);
        return await SendAsync(request, ct);
    }

    protected async Task<ServiceResult<T>> PostMultipartAsync<T>(
        string path,
        MultipartFormDataContent content,
        CancellationToken ct = default)
    {
        using var request = NewRequest(HttpMethod.Post, path, content);
        return await SendAsync<T>(request, ct);
    }

    protected async Task<ServiceResult> PostNoContentAsync(string path, CancellationToken ct = default)
    {
        using var request = NewRequest(HttpMethod.Post, path);
        return await SendAsync(request, ct);
    }

    protected async Task<ServiceResult> PostNoContentAsync(string path, object? body, CancellationToken ct = default)
    {
        using var content = body is null ? null : new StringContent(
            JsonSerializer.Serialize(body, _jsonOptions),
            System.Text.Encoding.UTF8,
            "application/json");
        using var request = NewRequest(HttpMethod.Post, path, content);
        return await SendAsync(request, ct);
    }

    private const string NetworkErrorKey =
        "Не удалось подключиться к серверу. Проверьте соединение и попробуйте ещё раз.";

    private async Task<ServiceResult<T>> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return NetworkError<T>();
        }

        using (response)
        {
            return await HandleResponse<T>(response);
        }
    }

    private async Task<ServiceResult> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            return NetworkError();
        }

        using (response)
        {
            return await HandleResponse(response);
        }
    }

    private static ServiceResult<T> NetworkError<T>() =>
        ServiceResult<T>.Fail(ServiceErrorKind.Network, I18n.T(NetworkErrorKey));

    private static ServiceResult NetworkError() =>
        ServiceResult.Fail(ServiceErrorKind.Network, I18n.T(NetworkErrorKey));

    private static HttpRequestMessage NewRequest(HttpMethod method, string path, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.AcceptLanguage.Clear();
        request.Headers.AcceptLanguage.ParseAdd(I18n.CurrentLanguage);
        return request;
    }

    private async Task<ServiceResult<T>> HandleResponse<T>(HttpResponseMessage response)
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            Unauthorized?.Invoke(this, new UnauthorizedEventArgs());
            return ServiceResult<T>.Fail(ServiceErrorKind.Forbidden, I18n.T("Требуется авторизация"));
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
            return ServiceResult.Fail(ServiceErrorKind.Forbidden, I18n.T("Требуется авторизация"));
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
        var (detail, errors) = await ReadProblem(response);
        return ServiceResult<T>.Fail(kind, detail ?? response.ReasonPhrase ?? string.Empty, errors);
    }

    private async Task<ServiceResult> ReadError(HttpResponseMessage response)
    {
        var kind = MapStatusCode(response.StatusCode);
        var (detail, errors) = await ReadProblem(response);
        return ServiceResult.Fail(kind, detail ?? response.ReasonPhrase ?? string.Empty, errors);
    }

    private static ServiceErrorKind MapStatusCode(HttpStatusCode status) => status switch
    {
        HttpStatusCode.BadRequest => ServiceErrorKind.BadRequest,
        HttpStatusCode.RequestEntityTooLarge => ServiceErrorKind.BadRequest,
        HttpStatusCode.NotFound => ServiceErrorKind.NotFound,
        HttpStatusCode.Forbidden => ServiceErrorKind.Forbidden,
        HttpStatusCode.Conflict => ServiceErrorKind.Conflict,
        HttpStatusCode.NotImplemented => ServiceErrorKind.NotImplemented,
        _ => ServiceErrorKind.NotImplemented
    };

    private static async Task<(string? Detail, IReadOnlyDictionary<string, string[]>? Errors)> ReadProblem(HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json))
                return (response.ReasonPhrase, null);

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Legacy Identity shape: [{ "code": "...", "description": "..." }]
            if (root.ValueKind == JsonValueKind.Array)
            {
                var messages = root.EnumerateArray()
                    .Select(item => item.ValueKind == JsonValueKind.Object && item.TryGetProperty("description", out var d)
                        ? d.GetString()
                        : item.ToString())
                    .Where(m => !string.IsNullOrWhiteSpace(m))
                    .Cast<string>()
                    .ToArray();

                if (messages.Length > 0)
                    return (messages[0], new Dictionary<string, string[]> { ["form"] = messages });
            }

            if (root.ValueKind == JsonValueKind.String)
                return (root.GetString(), null);

            if (root.ValueKind != JsonValueKind.Object)
                return (response.ReasonPhrase, null);

            Dictionary<string, string[]>? errors = null;
            if (root.TryGetProperty("errors", out var errorsEl) && errorsEl.ValueKind == JsonValueKind.Object)
            {
                errors = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
                foreach (var prop in errorsEl.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Array)
                    {
                        errors[prop.Name] = prop.Value.EnumerateArray()
                            .Select(v => v.GetString())
                            .Where(v => !string.IsNullOrWhiteSpace(v))
                            .Cast<string>()
                            .ToArray();
                    }
                    else if (prop.Value.ValueKind == JsonValueKind.String)
                    {
                        var text = prop.Value.GetString();
                        if (!string.IsNullOrWhiteSpace(text))
                            errors[prop.Name] = [text];
                    }
                }

                if (errors.Count == 0)
                    errors = null;
            }

            string? detail = null;
            if (root.TryGetProperty("detail", out var detailEl) && detailEl.ValueKind == JsonValueKind.String)
                detail = detailEl.GetString();

            if (errors is not null)
                detail = errors.Values.FirstOrDefault(v => v.Length > 0)?[0] ?? detail;

            if (string.IsNullOrWhiteSpace(detail)
                && root.TryGetProperty("title", out var titleEl)
                && titleEl.ValueKind == JsonValueKind.String)
                detail = titleEl.GetString();

            return (detail ?? response.ReasonPhrase, errors);
        }
        catch
        {
            return (response.ReasonPhrase, null);
        }
    }
}
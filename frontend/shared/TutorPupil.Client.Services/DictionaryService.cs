using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public class DictionaryService : ApiClient, IDictionaryService
{
    public DictionaryService(HttpClient httpClient, string baseUrl) : base(httpClient, baseUrl) { }

    public Task<ServiceResult<List<DictionaryEntryDto>>> GetAsync(
        string? sourceLanguage = null, string? targetLanguage = null, string? query = null,
        bool includeArchived = false, CancellationToken ct = default)
    {
        var qs = new List<string>();
        if (!string.IsNullOrWhiteSpace(sourceLanguage)) qs.Add($"sourceLanguage={Uri.EscapeDataString(sourceLanguage)}");
        if (!string.IsNullOrWhiteSpace(targetLanguage)) qs.Add($"targetLanguage={Uri.EscapeDataString(targetLanguage)}");
        if (!string.IsNullOrWhiteSpace(query)) qs.Add($"query={Uri.EscapeDataString(query)}");
        if (includeArchived) qs.Add("includeArchived=true");
        var q = qs.Count > 0 ? "?" + string.Join("&", qs) : string.Empty;
        return GetAsync<List<DictionaryEntryDto>>($"api/dictionary{q}", ct);
    }

    public Task<ServiceResult<DictionaryEntryDto>> CreateAsync(CreateDictionaryEntryRequest request, CancellationToken ct = default) =>
        PostAsync<DictionaryEntryDto>("api/dictionary", request, ct);

    public Task<ServiceResult<DictionaryEntryDto>> UpdateAsync(int id, UpdateDictionaryEntryRequest request, CancellationToken ct = default) =>
        PutAsync<DictionaryEntryDto>($"api/dictionary/{id}", request, ct);

    public Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/dictionary/{id}/archive", ct);

    public Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default) =>
        PostNoContentAsync($"api/dictionary/{id}/unarchive", ct);
}
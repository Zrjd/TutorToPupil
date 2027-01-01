using TutorPupil.Client.Contracts;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Contracts.Requests;

namespace TutorPupil.Client.Services;

public interface IDictionaryService
{
    Task<ServiceResult<List<DictionaryEntryDto>>> GetAsync(
        string? sourceLanguage = null, string? targetLanguage = null, string? query = null,
        bool includeArchived = false, string? scope = null, int? limit = null, CancellationToken ct = default);
    Task<ServiceResult<DictionaryEntryDto>> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ServiceResult<DictionaryEntryDto>> CreateAsync(CreateDictionaryEntryRequest request, CancellationToken ct = default);
    Task<ServiceResult<DictionaryEntryDto>> UpdateAsync(int id, UpdateDictionaryEntryRequest request, CancellationToken ct = default);
    Task<ServiceResult> ArchiveAsync(int id, CancellationToken ct = default);
    Task<ServiceResult> UnarchiveAsync(int id, CancellationToken ct = default);
}
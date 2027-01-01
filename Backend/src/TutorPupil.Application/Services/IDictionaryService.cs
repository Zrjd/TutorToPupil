using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IDictionaryService
    {
        /// <summary>
        /// Доступные записи: свои и общие. Фильтры по языкам и подстроке слова/перевода.
        /// 403 — учётная запись не привязана к преподавателю.
        /// </summary>
        Task<ServiceResult<List<DictionaryEntryDto>>> GetAsync(
            int userId,
            string? sourceLanguage,
            string? targetLanguage,
            string? query,
            bool includeArchived,
            string? scope = null,
            int? limit = null);

        /// <summary>
        /// Возвращает запись по идентификатору: свою или общую.
        /// 404 — записи нет или она принадлежит другому преподавателю.
        /// </summary>
        Task<ServiceResult<DictionaryEntryDto>> GetByIdAsync(int userId, int id);

        /// <summary>Создаёт запись преподавателя; 403 — нет привязки к преподавателю.</summary>
        Task<ServiceResult<DictionaryEntryDto>> CreateAsync(
            int userId, CreateDictionaryEntryRequest request);

        /// <summary>
        /// Изменяет запись преподавателя.
        /// 404 — записи нет или она чужая, 403 — общая запись только для чтения.
        /// </summary>
        Task<ServiceResult<DictionaryEntryDto>> UpdateAsync(
            int userId, int id, UpdateDictionaryEntryRequest request);

        /// <summary>Архивирует запись преподавателя; 409 — уже в архиве.</summary>
        Task<ServiceResult> ArchiveAsync(int userId, int id);

        /// <summary>Возвращает запись из архива; 409 — не в архиве.</summary>
        Task<ServiceResult> UnarchiveAsync(int userId, int id);
    }
}

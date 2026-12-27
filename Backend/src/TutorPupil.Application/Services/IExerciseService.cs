using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IExerciseService
    {
        /// <summary>Упражнения преподавателя, привязанного к учётной записи.</summary>
        Task<List<ExerciseDto>> GetByUserIdAsync(int userId, string? type, bool includeArchived);

        /// <summary>Упражнение с содержимым своего типа; null, если не найдено у этого преподавателя.</summary>
        Task<ExerciseDetailDto?> GetDetailAsync(int userId, int exerciseId);

        /// <summary>
        /// Создаёт словарное упражнение. Пары берутся из запроса или из доступных словарных записей.
        /// 403 — нет привязки к преподавателю, 404 — словарная запись не найдена или недоступна.
        /// </summary>
        Task<ServiceResult<ExerciseDto>> CreateVocabularyAsync(int userId, CreateVocabularyExerciseRequest request);

        /// <summary>Создаёт упражнение с пропусками; null, если учётная запись не привязана к преподавателю.</summary>
        Task<ExerciseDto?> CreateGapFillAsync(int userId, CreateGapFillExerciseRequest request);

        /// <summary>Создаёт упражнение на сборку предложения; null, если учётная запись не привязана к преподавателю.</summary>
        Task<ExerciseDto?> CreateSentenceBuildAsync(int userId, CreateSentenceBuildExerciseRequest request);

        /// <summary>
        /// Заменяет содержимое словарного упражнения.
        /// 404 — упражнения нет или оно чужое, 403 — нет привязки к преподавателю,
        /// 409 — правка запрещена после первой начатой попытки.
        /// </summary>
        Task<ServiceResult<ExerciseDto>> UpdateVocabularyAsync(int userId, int exerciseId, CreateVocabularyExerciseRequest request);

        /// <summary>Заменяет содержимое упражнения с пропусками; статусы как у <see cref="UpdateVocabularyAsync"/>.</summary>
        Task<ServiceResult<ExerciseDto>> UpdateGapFillAsync(int userId, int exerciseId, CreateGapFillExerciseRequest request);

        /// <summary>Заменяет содержимое упражнения на сборку; статусы как у <see cref="UpdateVocabularyAsync"/>.</summary>
        Task<ServiceResult<ExerciseDto>> UpdateSentenceBuildAsync(int userId, int exerciseId, CreateSentenceBuildExerciseRequest request);

        /// <summary>
        /// Переносит упражнение в архив. 403 — нет привязки к преподавателю,
        /// 404 — упражнения нет или оно чужое, 409 — уже в архиве.
        /// </summary>
        Task<ServiceResult> ArchiveAsync(int userId, int exerciseId);

        /// <summary>
        /// Возвращает упражнение из архива. 403 — нет привязки к преподавателю,
        /// 404 — упражнения нет или оно чужое, 409 — не в архиве.
        /// </summary>
        Task<ServiceResult> UnarchiveAsync(int userId, int exerciseId);

        /// <summary>
        /// Делает упражнение общедоступным для каталога. 403 — нет привязки к преподавателю,
        /// 404 — нет или чужое, 409 — уже общедоступно или упражнение в архиве.
        /// </summary>
        Task<ServiceResult> PublishAsync(int userId, int exerciseId);

        /// <summary>
        /// Снимает упражнение с публикации. 403 — нет привязки к преподавателю,
        /// 404 — нет или чужое, 409 — уже не общедоступно.
        /// </summary>
        Task<ServiceResult> UnpublishAsync(int userId, int exerciseId);

        /// <summary>Общедоступные неархивные упражнения, новые сверху.</summary>
        Task<List<ExerciseDto>> GetPublicAsync(string? type, string? query);

        /// <summary>Детали общедоступного неархивного упражнения; null, если не найдено.</summary>
        Task<ExerciseDetailDto?> GetPublicDetailAsync(int exerciseId);

        /// <summary>
        /// Проверяет ответы словарного упражнения без сохранения попытки.
        /// 403 — нет привязки к преподавателю, 404 — упражнения нет или оно чужое приватное,
        /// 409 — тип не совпадает, дубли или чужие идентификаторы.
        /// </summary>
        Task<ServiceResult<ExerciseTestResultDto>> TestVocabularyAsync(int userId, int exerciseId, SubmitVocabularyRequest request);

        /// <summary>Проверяет ответы упражнения с пропусками; статусы как у <see cref="TestVocabularyAsync"/>.</summary>
        Task<ServiceResult<ExerciseTestResultDto>> TestGapFillAsync(int userId, int exerciseId, SubmitGapFillRequest request);

        /// <summary>Проверяет ответы упражнения на сборку; статусы как у <see cref="TestVocabularyAsync"/>.</summary>
        Task<ServiceResult<ExerciseTestResultDto>> TestSentenceBuildAsync(int userId, int exerciseId, SubmitSentenceBuildRequest request);
    }
}

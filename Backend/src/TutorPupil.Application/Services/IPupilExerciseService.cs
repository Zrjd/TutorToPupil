using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IPupilExerciseService
    {
        /// <summary>
        /// Выдачи упражнений ученику: напрямую и через его группы.
        /// 403 — учётная запись не привязана к ученику.
        /// </summary>
        Task<ServiceResult<List<PupilAssignmentListItemDto>>> GetAssignmentsAsync(int userId);

        /// <summary>
        /// Создаёт самостоятельную выдачу общедоступного упражнения ученику или возвращает
        /// уже созданную. 403 — нет привязки к ученику, 404 — упражнение не публичное или в архиве.
        /// </summary>
        Task<ServiceResult<TakePublicAssignmentDto>> TakePublicAsync(int userId, int exerciseId);

        /// <summary>Выдача с содержимым упражнения; 404 — чужое или нет, 403 — нет привязки.</summary>
        Task<ServiceResult<PupilAssignmentDetailDto>> GetAssignmentAsync(int userId, int assignmentId);

        /// <summary>
        /// Сдаёт попытку словарного упражнения, проверяет ответы и ставит первую блокировку упражнения.
        /// 404 — чужая/нет выдача, 403 — нет привязки, 409 — тип упражнения не совпадает.
        /// Сдача после срока разрешена и помечается признаком опоздания.
        /// </summary>
        Task<ServiceResult<SubmissionResultDto>> SubmitVocabularyAsync(int userId, int assignmentId, SubmitVocabularyRequest request);

        /// <summary>Сдаёт попытку упражнения с пропусками; статусы как у <see cref="SubmitVocabularyAsync"/>.</summary>
        Task<ServiceResult<SubmissionResultDto>> SubmitGapFillAsync(int userId, int assignmentId, SubmitGapFillRequest request);

        /// <summary>Сдаёт попытку упражнения на сборку; статусы как у <see cref="SubmitVocabularyAsync"/>.</summary>
        Task<ServiceResult<SubmissionResultDto>> SubmitSentenceBuildAsync(int userId, int assignmentId, SubmitSentenceBuildRequest request);

        /// <summary>Попытки ученика по одной выдаче; 404 — чужая/нет выдача, 403 — нет привязки.</summary>
        Task<ServiceResult<List<SubmissionResultDto>>> GetSubmissionsAsync(int userId, int assignmentId);

        /// <summary>Одна попытка ученика с проверенными ответами; 404 — чужая или нет.</summary>
        Task<ServiceResult<SubmissionResultDto>> GetSubmissionAsync(int userId, int submissionId);
    }
}

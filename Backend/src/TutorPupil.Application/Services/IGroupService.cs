using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;

namespace TutorPupil.Application.Services
{
    public interface IGroupService
    {
        /// <summary>
        /// Группы текущего преподавателя.
        /// 403 — учётная запись не привязана к преподавателю.
        /// </summary>
        Task<ServiceResult<List<GroupDto>>> GetByUserIdAsync(int userId, bool includeArchived);

        /// <summary>
        /// Группа с участниками; 404 — группы нет или она чужая, 403 — нет привязки.
        /// </summary>
        Task<ServiceResult<GroupDetailDto>> GetDetailAsync(int userId, int groupId);

        /// <summary>
        /// Создаёт группу; 403 — нет привязки к преподавателю.
        /// </summary>
        Task<ServiceResult<GroupDto>> CreateAsync(int userId, CreateGroupRequest request);

        /// <summary>
        /// Меняет название группы; 404 — группы нет или она чужая, 403 — нет привязки.
        /// </summary>
        Task<ServiceResult<GroupDto>> UpdateAsync(int userId, int groupId, UpdateGroupRequest request);

        /// <summary>Переносит группу в архив; 409 — уже в архиве.</summary>
        Task<ServiceResult> ArchiveAsync(int userId, int groupId);

        /// <summary>Возвращает группу из архива; 409 — не в архиве.</summary>
        Task<ServiceResult> UnarchiveAsync(int userId, int groupId);

        /// <summary>
        /// Добавляет ученика в группу.
        /// 404 — группы или ученика нет, 403 — нет привязки, 409 — ученик уже в группе.
        /// </summary>
        Task<ServiceResult<GroupMemberDto>> AddMemberAsync(
            int userId, int groupId, AddGroupMemberRequest request);

        /// <summary>
        /// Удаляет ученика из группы; 404 — группы нет или ученик не в ней, 403 — нет привязки.
        /// </summary>
        Task<ServiceResult> RemoveMemberAsync(int userId, int groupId, int pupilId);
    }
}

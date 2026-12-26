using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class GroupRepository : IGroupService
    {
        private readonly AppDbContext _db;

        public GroupRepository(AppDbContext db) => _db = db;

        public async Task<ServiceResult<List<GroupDto>>> GetByUserIdAsync(
            int userId, bool includeArchived)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<List<GroupDto>>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var groups = _db.Groups
                .AsNoTracking()
                .Where(g => g.TutorId == tutorId.Value);

            if (!includeArchived)
            {
                groups = groups.Where(g => !g.IsArchived);
            }

            var result = await groups
                .OrderBy(g => g.Name)
                .ThenBy(g => g.Id)
                .Select(g => new GroupDto(g.Id, g.TutorId, g.Name, g.CreatedAt, g.IsArchived))
                .ToListAsync();

            return ServiceResult<List<GroupDto>>.Ok(result);
        }

        public async Task<ServiceResult<GroupDetailDto>> GetDetailAsync(int userId, int groupId)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<GroupDetailDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var group = await _db.Groups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == groupId && g.TutorId == tutorId.Value);
            if (group is null)
            {
                return ServiceResult<GroupDetailDto>.NotFound("Группа не найдена.");
            }

            var members = await _db.GroupMembers
                .AsNoTracking()
                .Where(m => m.GroupId == group.Id)
                .OrderBy(m => m.Pupil.Name)
                .ThenBy(m => m.Id)
                .Select(m => new GroupMemberDto(
                    m.Id, m.GroupId, m.PupilId, m.Pupil.Name, m.JoinedAt))
                .ToListAsync();

            return ServiceResult<GroupDetailDto>.Ok(
                new GroupDetailDto(MapGroup(group), members));
        }

        public async Task<ServiceResult<GroupDto>> CreateAsync(
            int userId, CreateGroupRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<GroupDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var entity = new GroupEntity
            {
                TutorId = tutorId.Value,
                Name = request.Name.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _db.Groups.Add(entity);
            await _db.SaveChangesAsync();

            return ServiceResult<GroupDto>.Ok(MapGroup(entity));
        }

        public async Task<ServiceResult<GroupDto>> UpdateAsync(
            int userId, int groupId, UpdateGroupRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<GroupDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var group = await _db.Groups
                .FirstOrDefaultAsync(g => g.Id == groupId && g.TutorId == tutorId.Value);
            if (group is null)
            {
                return ServiceResult<GroupDto>.NotFound("Группа не найдена.");
            }

            group.Name = request.Name.Trim();
            await _db.SaveChangesAsync();

            return ServiceResult<GroupDto>.Ok(MapGroup(group));
        }

        public Task<ServiceResult> ArchiveAsync(int userId, int groupId) =>
            SetArchivedAsync(userId, groupId, true);

        public Task<ServiceResult> UnarchiveAsync(int userId, int groupId) =>
            SetArchivedAsync(userId, groupId, false);

        public async Task<ServiceResult<GroupMemberDto>> AddMemberAsync(
            int userId, int groupId, AddGroupMemberRequest request)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult<GroupMemberDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var group = await _db.Groups
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == groupId && g.TutorId == tutorId.Value);
            if (group is null)
            {
                return ServiceResult<GroupMemberDto>.NotFound("Группа не найдена.");
            }

            var pupil = await _db.Pupils
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == request.PupilId);
            if (pupil is null)
            {
                return ServiceResult<GroupMemberDto>.NotFound("Ученик не найден.");
            }

            var isActiveStudent = await _db.TutorStudentLinks.AnyAsync(l =>
                l.TutorId == tutorId.Value && l.PupilId == pupil.Id && l.IsActive);
            if (!isActiveStudent)
            {
                return ServiceResult<GroupMemberDto>.Conflict(
                    "В группу можно добавить только активного ученика.");
            }

            var exists = await _db.GroupMembers
                .AnyAsync(m => m.GroupId == group.Id && m.PupilId == pupil.Id);
            if (exists)
            {
                return ServiceResult<GroupMemberDto>.Conflict("Ученик уже состоит в группе.");
            }

            var member = new GroupMemberEntity
            {
                GroupId = group.Id,
                PupilId = pupil.Id,
                JoinedAt = DateTime.UtcNow
            };

            _db.GroupMembers.Add(member);
            await _db.SaveChangesAsync();

            return ServiceResult<GroupMemberDto>.Ok(new GroupMemberDto(
                member.Id, member.GroupId, member.PupilId, pupil.Name, member.JoinedAt));
        }

        public async Task<ServiceResult> RemoveMemberAsync(
            int userId, int groupId, int pupilId)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var groupExists = await _db.Groups
                .AnyAsync(g => g.Id == groupId && g.TutorId == tutorId.Value);
            if (!groupExists)
            {
                return ServiceResult.NotFound("Группа не найдена.");
            }

            var member = await _db.GroupMembers
                .FirstOrDefaultAsync(m => m.GroupId == groupId && m.PupilId == pupilId);
            if (member is null)
            {
                return ServiceResult.NotFound("Ученик не состоит в группе.");
            }

            _db.GroupMembers.Remove(member);
            await _db.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<ServiceResult> SetArchivedAsync(
            int userId, int groupId, bool archived)
        {
            var tutorId = await ResolveTutorIdAsync(userId);
            if (tutorId is null)
            {
                return ServiceResult.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var group = await _db.Groups
                .FirstOrDefaultAsync(g => g.Id == groupId && g.TutorId == tutorId.Value);
            if (group is null)
            {
                return ServiceResult.NotFound("Группа не найдена.");
            }

            if (group.IsArchived == archived)
            {
                return ServiceResult.Conflict(
                    archived ? "Группа уже в архиве." : "Группа не в архиве.");
            }

            group.IsArchived = archived;
            await _db.SaveChangesAsync();

            return ServiceResult.Ok();
        }

        private async Task<int?> ResolveTutorIdAsync(int userId) =>
            await _db.Tutors
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync();

        private static GroupDto MapGroup(GroupEntity group) =>
            new(group.Id, group.TutorId, group.Name, group.CreatedAt, group.IsArchived);
    }
}

namespace TutorPupil.Application.DTO
{
    /// <summary>Группа с участниками.</summary>
    /// <param name="Group">Данные группы.</param>
    /// <param name="Members">Участники группы.</param>
    public record GroupDetailDto(
        GroupDto Group,
        IReadOnlyList<GroupMemberDto> Members
    );
}

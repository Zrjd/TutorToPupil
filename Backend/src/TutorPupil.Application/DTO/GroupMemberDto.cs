namespace TutorPupil.Application.DTO
{
    /// <summary>Участник группы.</summary>
    /// <param name="Id">Идентификатор записи об участии.</param>
    /// <param name="GroupId">Идентификатор группы.</param>
    /// <param name="PupilId">Идентификатор ученика.</param>
    /// <param name="PupilName">Имя ученика.</param>
    /// <param name="JoinedAt">Время добавления в группу в UTC.</param>
    public record GroupMemberDto(
        int Id,
        int GroupId,
        int PupilId,
        string PupilName,
        DateTime JoinedAt
    );
}

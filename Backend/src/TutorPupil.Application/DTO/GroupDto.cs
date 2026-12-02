namespace TutorPupil.Application.DTO
{
    /// <summary>Группа учеников у преподавателя.</summary>
    /// <param name="Id">Идентификатор группы.</param>
    /// <param name="TutorId">Идентификатор преподавателя-владельца.</param>
    /// <param name="Name">Название группы.</param>
    /// <param name="CreatedAt">Время создания в UTC.</param>
    /// <param name="IsArchived">Признак архивной группы.</param>
    public record GroupDto(
        int Id,
        int TutorId,
        string Name,
        DateTime CreatedAt,
        bool IsArchived
    );
}

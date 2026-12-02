namespace TutorPupil.Application.Requests
{
    /// <summary>Создание группы учеников.</summary>
    /// <param name="Name">Название группы.</param>
    public record CreateGroupRequest(string Name);

    /// <summary>Изменение названия группы.</summary>
    /// <param name="Name">Новое название группы.</param>
    public record UpdateGroupRequest(string Name);

    /// <summary>Добавление ученика в группу.</summary>
    /// <param name="PupilId">Идентификатор ученика.</param>
    public record AddGroupMemberRequest(int PupilId);
}

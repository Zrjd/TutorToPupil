namespace TutorPupil.Client.Contracts;

/// <summary>Клиентская модель ошибки RFC 7807 (ProblemDetails), возвращаемая бэкендом.</summary>
/// <param name="Type">URI идентификатора типа проблемы.</param>
/// <param name="Title">Краткое описание проблемы.</param>
/// <param name="Status">HTTP-код ответа.</param>
/// <param name="Detail">Детальное описание проблемы.</param>
/// <param name="Instance">URI конкретного экземпляра проблемы.</param>
public sealed record ProblemDetails(
    string? Type,
    string? Title,
    int? Status,
    string? Detail,
    string? Instance);
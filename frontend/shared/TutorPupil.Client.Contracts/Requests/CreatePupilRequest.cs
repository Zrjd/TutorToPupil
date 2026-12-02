namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос на создание ученика.</summary>
/// <param name="Name">Имя ученика.</param>
/// <param name="Grade">Класс обучения.</param>
/// <param name="ContactInfo">Телефон или электронная почта.</param>
public record CreatePupilRequest(string Name, int Grade, string ContactInfo);
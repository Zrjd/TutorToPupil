namespace TutorPupil.Application.Requests;

/// <summary>Запрос на создание преподавателя.</summary>
/// <param name="Name">Имя преподавателя.</param>
/// <param name="Subject">Предмет.</param>
/// <param name="HourlyRate">Стоимость часа занятий; должна быть больше нуля.</param>
public record CreateTutorRequest(string Name, string Subject, decimal HourlyRate);

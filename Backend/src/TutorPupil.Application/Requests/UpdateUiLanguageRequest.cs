using TutorPupil.Application.Resources;

namespace TutorPupil.Application.Requests;

/// <summary>Смена языка интерфейса пользователя.</summary>
public record UpdateUiLanguageRequest(string Language);

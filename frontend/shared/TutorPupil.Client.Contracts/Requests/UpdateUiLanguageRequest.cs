namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос смены языка интерфейса пользователя.</summary>
public sealed class UpdateUiLanguageRequest
{
    public string Language { get; set; } = "en";
}

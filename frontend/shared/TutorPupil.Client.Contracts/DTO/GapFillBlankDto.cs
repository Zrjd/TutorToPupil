namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Пропуск в предложении и допустимые ответы для него.</summary>
/// <param name="Id">Идентификатор пропуска.</param>
/// <param name="ItemId">Идентификатор предложения.</param>
/// <param name="Position">Позиция пропуска слева направо, начиная с 1.</param>
/// <param name="AcceptedAnswers">JSON-массив допустимых ответов.</param>
public record GapFillBlankDto(
    int Id,
    int ItemId,
    int Position,
    string AcceptedAnswers);
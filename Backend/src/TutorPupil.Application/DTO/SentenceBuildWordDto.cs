namespace TutorPupil.Application.DTO
{
    /// <summary>Слово в банке слов задания на сборку предложения.</summary>
    /// <param name="Id">Идентификатор слова.</param>
    /// <param name="ItemId">Идентификатор предложения.</param>
    /// <param name="Word">Слово.</param>
    /// <param name="BankOrder">Порядок показа в банке слов.</param>
    /// <param name="AnswerPosition">Правильная позиция в предложении; пусто для лишнего слова.</param>
    public record SentenceBuildWordDto(
        int Id,
        int ItemId,
        string Word,
        int BankOrder,
        int? AnswerPosition
    );
}

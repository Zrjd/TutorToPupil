namespace TutorPupil.Application.DTO
{
    /// <summary>Ответ ученика по одному предложению в задании на сборку предложения.</summary>
    /// <param name="Id">Идентификатор ответа.</param>
    /// <param name="SubmissionId">Идентификатор попытки.</param>
    /// <param name="ItemId">Идентификатор предложения.</param>
    /// <param name="SelectedWordIds">JSON-массив идентификаторов слов в выбранном порядке.</param>
    /// <param name="IsCorrect">Признак верного ответа.</param>
    public record SentenceBuildAnswerDto(
        int Id,
        int SubmissionId,
        int ItemId,
        string SelectedWordIds,
        bool IsCorrect
    );
}

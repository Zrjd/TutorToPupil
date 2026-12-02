namespace TutorPupil.Application.DTO
{
    /// <summary>Ответ ученика по одному слову в словарном задании.</summary>
    /// <param name="Id">Идентификатор ответа.</param>
    /// <param name="SubmissionId">Идентификатор попытки.</param>
    /// <param name="ItemId">Идентификатор слова.</param>
    /// <param name="GivenText">Введённый учеником перевод.</param>
    /// <param name="IsCorrect">Признак верного ответа.</param>
    public record VocabularyAnswerDto(
        int Id,
        int SubmissionId,
        int ItemId,
        string GivenText,
        bool IsCorrect
    );
}

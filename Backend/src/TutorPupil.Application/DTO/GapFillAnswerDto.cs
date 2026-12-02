namespace TutorPupil.Application.DTO
{
    /// <summary>Ответ ученика по одному пропуску в задании с пропусками.</summary>
    /// <param name="Id">Идентификатор ответа.</param>
    /// <param name="SubmissionId">Идентификатор попытки.</param>
    /// <param name="BlankId">Идентификатор пропуска.</param>
    /// <param name="GivenText">Введённый учеником текст.</param>
    /// <param name="IsCorrect">Признак верного ответа.</param>
    public record GapFillAnswerDto(
        int Id,
        int SubmissionId,
        int BlankId,
        string GivenText,
        bool IsCorrect
    );
}

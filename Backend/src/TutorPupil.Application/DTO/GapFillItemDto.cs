namespace TutorPupil.Application.DTO
{
    /// <summary>Предложение с пропусками в упражнении типа GapFill.</summary>
    /// <param name="Id">Идентификатор предложения.</param>
    /// <param name="ExerciseId">Идентификатор упражнения.</param>
    /// <param name="Order">Порядок в упражнении, начиная с 1.</param>
    /// <param name="Text">Текст предложения; каждый пропуск отмечен ___ .</param>
    /// <param name="Distractors">JSON-массив лишних слов для банка слов; порядок не важен.</param>
    public record GapFillItemDto(
        int Id,
        int ExerciseId,
        int Order,
        string Text,
        string Distractors
    );
}

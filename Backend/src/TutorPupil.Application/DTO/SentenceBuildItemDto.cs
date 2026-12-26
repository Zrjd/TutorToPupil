namespace TutorPupil.Application.DTO
{
    /// <summary>Предложение для сборки из слов с подсказкой-переводом.</summary>
    /// <param name="Id">Идентификатор предложения.</param>
    /// <param name="ExerciseId">Идентификатор упражнения.</param>
    /// <param name="Order">Порядок в упражнении, начиная с 1.</param>
    /// <param name="Original">Оригинальное предложение.</param>
    /// <param name="Translation">Перевод, показанный как подсказка.</param>
    public record SentenceBuildItemDto(
        int Id,
        int ExerciseId,
        int Order,
        string Original,
        string Translation
    );
}

namespace TutorPupil.Application.Requests;

/// <summary>Запрос на создание упражнения на сборку предложения из слов.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Предложения для сборки.</param>
public record CreateSentenceBuildExerciseRequest(string Title, List<CreateSentenceBuildItemRequest> Items);

/// <summary>Предложение для сборки в запросе на создание.</summary>
/// <param name="Original">Оригинальное предложение; сервер делит его на слова.</param>
/// <param name="Translation">Перевод, показанный как подсказка.</param>
/// <param name="ExtraWords">Лишние слова; пусто или null — без лишних слов.</param>
/// <param name="Words">Старый формат слов; поддерживается для обратной совместимости.</param>
public record CreateSentenceBuildItemRequest(
    string? Original,
    string Translation,
    List<string>? ExtraWords = null,
    List<CreateSentenceBuildWordRequest>? Words = null);

/// <summary>Слово в банке слов.</summary>
/// <param name="Word">Слово.</param>
/// <param name="AnswerPosition">Правильная позиция в предложении, начиная с 1; пусто для лишнего слова.</param>
public record CreateSentenceBuildWordRequest(string Word, int? AnswerPosition);

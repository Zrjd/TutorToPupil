namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос на создание упражнения на сборку предложения.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Предложения для сборки.</param>
public record CreateSentenceBuildExerciseRequest(string Title, List<CreateSentenceBuildItemRequest> Items);

/// <summary>Предложение для сборки в запросе на создание.</summary>
/// <param name="Original">Оригинальное предложение; сервер делит его на слова.</param>
/// <param name="Translation">Перевод-подсказка.</param>
/// <param name="ExtraWords">Лишние слова; пусто — без лишних слов.</param>
/// <param name="Words">Старый формат слов; используется мобильным редактором до обновления.</param>
public record CreateSentenceBuildItemRequest(
    string? Original,
    string Translation,
    List<string>? ExtraWords = null,
    List<CreateSentenceBuildWordRequest>? Words = null)
{
    /// <summary>Старый формат запроса: перевод и готовые слова.</summary>
    public CreateSentenceBuildItemRequest(string translation, List<CreateSentenceBuildWordRequest> words)
        : this(null, translation, null, words)
    {
    }
}

/// <summary>Слово в банке слов.</summary>
/// <param name="Word">Слово.</param>
/// <param name="AnswerPosition">Правильная позиция в предложении; пусто для лишнего слова.</param>
public record CreateSentenceBuildWordRequest(string Word, int? AnswerPosition);
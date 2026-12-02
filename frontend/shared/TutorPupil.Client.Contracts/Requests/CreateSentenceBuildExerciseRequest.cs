namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Запрос на создание упражнения на сборку предложения.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Предложения для сборки.</param>
public record CreateSentenceBuildExerciseRequest(string Title, List<CreateSentenceBuildItemRequest> Items);

/// <summary>Предложение для сборки в запросе на создание.</summary>
/// <param name="Translation">Перевод-подсказка.</param>
/// <param name="Words">Слова ответа и лишние слова.</param>
public record CreateSentenceBuildItemRequest(string Translation, List<CreateSentenceBuildWordRequest> Words);

/// <summary>Слово в банке слов.</summary>
/// <param name="Word">Слово.</param>
/// <param name="AnswerPosition">Правильная позиция в предложении; пусто для лишнего слова.</param>
public record CreateSentenceBuildWordRequest(string Word, int? AnswerPosition);
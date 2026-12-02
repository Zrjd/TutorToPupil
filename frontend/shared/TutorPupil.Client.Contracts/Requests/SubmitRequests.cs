namespace TutorPupil.Client.Contracts.Requests;

/// <summary>Ответы на словарное упражнение.</summary>
/// <param name="Answers">Пары: идентификатор элемента — введённый перевод.</param>
public record SubmitVocabularyRequest(List<VocabularyAnswer> Answers);

/// <summary>Ответ на один элемент словарного упражнения.</summary>
/// <param name="ItemId">Идентификатор элемента.</param>
/// <param name="GivenTranslation">Введённый перевод.</param>
public record VocabularyAnswer(int ItemId, string GivenTranslation);

/// <summary>Ответы на упражнение с пропусками.</summary>
/// <param name="Answers">Пары: идентификатор пропуска — введённый ответ.</param>
public record SubmitGapFillRequest(List<GapFillAnswer> Answers);

/// <summary>Ответ на один пропуск.</summary>
/// <param name="BlankId">Идентификатор пропуска.</param>
/// <param name="GivenAnswer">Введённый ответ.</param>
public record GapFillAnswer(int BlankId, string GivenAnswer);

/// <summary>Ответы на упражнение на сборку предложения.</summary>
/// <param name="Answers">Пары: идентификатор предложения — упорядоченные идентификаторы слов.</param>
public record SubmitSentenceBuildRequest(List<SentenceBuildAnswer> Answers);

/// <summary>Ответ на одно предложение для сборки.</summary>
/// <param name="ItemId">Идентификатор предложения.</param>
/// <param name="WordIds">Идентификаторы слов в правильном порядке.</param>
public record SentenceBuildAnswer(int ItemId, List<int> WordIds);
namespace TutorPupil.Application.Requests;

/// <summary>Ответы ученика в словарном упражнении.</summary>
/// <param name="Answers">Ответы по словам.</param>
public record SubmitVocabularyRequest(List<SubmitVocabularyAnswerRequest> Answers);

/// <summary>Ответ по одному слову.</summary>
/// <param name="ItemId">Идентификатор пары «слово — перевод».</param>
/// <param name="GivenText">Введённый перевод.</param>
public record SubmitVocabularyAnswerRequest(int ItemId, string GivenText);

/// <summary>Ответы ученика в упражнении с пропусками.</summary>
/// <param name="Answers">Ответы по пропускам.</param>
public record SubmitGapFillRequest(List<SubmitGapFillAnswerRequest> Answers);

/// <summary>Ответ по одному пропуску.</summary>
/// <param name="BlankId">Идентификатор пропуска.</param>
/// <param name="GivenText">Введённый текст.</param>
public record SubmitGapFillAnswerRequest(int BlankId, string GivenText);

/// <summary>Ответы ученика в упражнении на сборку предложения.</summary>
/// <param name="Answers">Ответы по предложениям.</param>
public record SubmitSentenceBuildRequest(List<SubmitSentenceBuildAnswerRequest> Answers);

/// <summary>Ответ по одному предложению.</summary>
/// <param name="ItemId">Идентификатор предложения.</param>
/// <param name="SelectedWordIds">Идентификаторы слов в выбранном порядке.</param>
public record SubmitSentenceBuildAnswerRequest(int ItemId, List<int> SelectedWordIds);

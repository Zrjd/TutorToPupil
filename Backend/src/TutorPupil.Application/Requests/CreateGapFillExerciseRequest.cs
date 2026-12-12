namespace TutorPupil.Application.Requests;

/// <summary>Запрос на создание упражнения с пропусками.</summary>
/// <param name="Title">Название упражнения.</param>
/// <param name="Items">Предложения с пропусками.</param>
public record CreateGapFillExerciseRequest(string Title, List<CreateGapFillItemRequest> Items);

/// <summary>Предложение с пропусками в запросе на создание.</summary>
/// <param name="Text">Текст предложения; каждый пропуск отмечен ___ .</param>
/// <param name="Blanks">Пропуски слева направо.</param>
/// <param name="Distractors">Лишние слова для банка слов; необязательно.</param>
public record CreateGapFillItemRequest(
    string Text,
    List<CreateGapFillBlankRequest> Blanks,
    List<string>? Distractors = null);

/// <summary>Пропуск и допустимые ответы для него.</summary>
/// <param name="AcceptedAnswers">Допустимые ответы; порядок не важен.</param>
public record CreateGapFillBlankRequest(List<string> AcceptedAnswers);

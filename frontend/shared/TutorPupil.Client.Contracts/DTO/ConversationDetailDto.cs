namespace TutorPupil.Client.Contracts.DTO;

/// <summary>Диалог с участниками.</summary>
/// <param name="Conversation">Данные диалога.</param>
/// <param name="Participants">Участники диалога.</param>
public record ConversationDetailDto(
    ConversationDto Conversation,
    IReadOnlyList<ConversationParticipantDto> Participants);
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Переписка: личные диалоги и общие чаты групп.</summary>
[ApiController]
[Authorize(Roles = "Tutor,Pupil")]
[Route("api/conversations")]
public class ConversationsController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IConversationService _conversationService;

    public ConversationsController(IConversationService conversationService)
    {
        _conversationService = conversationService;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Диалоги текущего пользователя.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ConversationListItemDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> GetMine()
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.GetMineAsync(userId.Value);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Диалог с участниками.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ConversationDetailDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.GetDetailAsync(userId.Value, id);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Создаёт личный диалог с учеником. Только преподаватель.</summary>
    [HttpPost("direct")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(ConversationDetailDto), 200)]
    [ProducesResponseType(typeof(ConversationDetailDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> CreateDirect([FromBody] CreateDirectConversationRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.CreateDirectAsync(userId.Value, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Создаёт общий чат группы. Только преподаватель-владелец.</summary>
    [HttpPost("group")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(ConversationDetailDto), 200)]
    [ProducesResponseType(typeof(ConversationDetailDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> CreateGroup([FromBody] CreateGroupConversationRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.CreateGroupAsync(userId.Value, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Сообщения диалога от старых к новым.</summary>
    [HttpGet("{id:int}/messages")]
    [ProducesResponseType(typeof(List<MessageDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetMessages(
        int id,
        [FromQuery] int? before = null,
        [FromQuery] int limit = 50)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.GetMessagesAsync(userId.Value, id, before, limit);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Отправляет сообщение в диалог.</summary>
    [HttpPost("{id:int}/messages")]
    [ProducesResponseType(typeof(MessageDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> SendMessage(int id, [FromBody] SendMessageRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _conversationService.SendMessageAsync(userId.Value, id, request);
        return FromResult(
            result,
            value => Created($"/api/conversations/{id}/messages/{value.Id}", value));
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromError(ServiceErrorKind error, string? detail)
    {
        var (status, title) = error switch
        {
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Диалог не найден"),
            ServiceErrorKind.Forbidden => (StatusCodes.Status403Forbidden, "Доступ запрещён"),
            ServiceErrorKind.Conflict => (StatusCodes.Status409Conflict, "Операция запрещена"),
            _ => (StatusCodes.Status501NotImplemented, "Метод не реализован")
        };

        return StatusCode(status, new ProblemDetails
        {
            Title = title,
            Detail = detail,
            Status = status
        });
    }

    private IActionResult AccountNotLinked() =>
        StatusCode(
            StatusCodes.Status403Forbidden,
            new ProblemDetails
            {
                Title = "Учётная запись не привязана к профилю",
                Detail = "Обратитесь к администратору, чтобы связать учётную запись с профилем преподавателя или ученика.",
                Status = 403
            });
}

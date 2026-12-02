using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Работа преподавателя с группами учеников.</summary>
[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/groups")]
public class GroupsController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IGroupService _groupService;

    public GroupsController(IGroupService groupService)
    {
        _groupService = groupService;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Группы текущего преподавателя.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<GroupDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> GetMine([FromQuery] bool includeArchived = false)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.GetByUserIdAsync(userId.Value, includeArchived);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Группа с участниками.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(GroupDetailDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.GetDetailAsync(userId.Value, id);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Создаёт группу.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(GroupDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> Create([FromBody] CreateGroupRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.CreateAsync(userId.Value, request);
        return FromResult(result, value => Created($"/api/groups/{value.Id}", value));
    }

    /// <summary>Меняет название группы.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(GroupDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateGroupRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.UpdateAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Переносит группу в архив.</summary>
    [HttpPost("{id:int}/archive")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Archive(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.ArchiveAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Возвращает группу из архива.</summary>
    [HttpPost("{id:int}/unarchive")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Unarchive(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.UnarchiveAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Добавляет ученика в группу.</summary>
    [HttpPost("{id:int}/members")]
    [ProducesResponseType(typeof(GroupMemberDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> AddMember(int id, [FromBody] AddGroupMemberRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.AddMemberAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Удаляет ученика из группы.</summary>
    [HttpDelete("{id:int}/members/{pupilId:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> RemoveMember(int id, int pupilId)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _groupService.RemoveMemberAsync(userId.Value, id, pupilId);
        return FromResult(result);
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromResult(ServiceResult result) =>
        result.IsSuccess ? NoContent() : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromError(ServiceErrorKind error, string? detail)
    {
        var (status, title) = error switch
        {
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Группа не найдена"),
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
                Title = "Учётная запись не привязана к преподавателю",
                Detail = "Обратитесь к администратору, чтобы связать учётную запись с профилем преподавателя.",
                Status = 403
            });
}

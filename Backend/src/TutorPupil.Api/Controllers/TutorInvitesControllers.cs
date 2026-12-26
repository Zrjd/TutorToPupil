using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/tutor-invites")]
public class TutorInvitesController : ControllerBase
{
    private readonly ITutorInviteService _service;

    public TutorInvitesController(ITutorInviteService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<TutorInviteDto>), 200)]
    public async Task<IActionResult> GetMine()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.GetMineAsync(userId);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(TutorInviteDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<IActionResult> Create([FromBody] CreateTutorInviteRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.CreateAsync(userId, request);
        return result.IsSuccess
            ? Created($"/api/tutor-invites/{result.Value!.Id}", result.Value)
            : Error(result);
    }

    [HttpPost("{id:int}/revoke")]
    [ProducesResponseType(204)]
    public async Task<IActionResult> Revoke(int id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.RevokeAsync(userId, id);
        return result.IsSuccess ? NoContent() : Error(result);
    }

    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        return int.TryParse(User.FindFirst("uid")?.Value, out userId);
    }

    private IActionResult Error<T>(ServiceResult<T> result) => Error(result.Error, result.Detail);

    private IActionResult Error(ServiceResult result) => Error(result.Error, result.Detail);

    private IActionResult Error(ServiceErrorKind? error, string? detail)
    {
        var status = error switch
        {
            ServiceErrorKind.NotFound => 404,
            ServiceErrorKind.Forbidden => 403,
            ServiceErrorKind.Conflict => 409,
            _ => 501
        };
        return StatusCode(status, new ProblemDetails
        {
            Title = status == 404 ? "Не найдено" : "Операция недоступна",
            Detail = detail,
            Status = status
        });
    }
}

[ApiController]
[Authorize(Roles = "Pupil")]
[Route("api/invites")]
public class InvitesController : ControllerBase
{
    private readonly ITutorInviteService _service;

    public InvitesController(ITutorInviteService service) => _service = service;

    [HttpGet("{token}")]
    [ProducesResponseType(typeof(TutorCardDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> ResolveToken(string token)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.ResolveTokenAsync(userId, token);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    [HttpPost("resolve-code")]
    [ProducesResponseType(typeof(TutorCardDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> ResolveCode([FromBody] ResolveInviteCodeRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.ResolveCodeAsync(userId, request.Code);
        return result.IsSuccess ? Ok(result.Value) : Error(result);
    }

    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        return int.TryParse(User.FindFirst("uid")?.Value, out userId);
    }

    private IActionResult Error<T>(ServiceResult<T> result)
    {
        var status = result.Error == ServiceErrorKind.Forbidden ? 403 : 404;
        return StatusCode(status, new ProblemDetails
        {
            Title = status == 404 ? "Приглашение недействительно" : "Доступ запрещён",
            Detail = result.Detail,
            Status = status
        });
    }
}

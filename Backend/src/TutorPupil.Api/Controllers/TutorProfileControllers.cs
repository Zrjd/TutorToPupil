using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/levels")]
public class LevelsController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LevelDto>), 200)]
    public IActionResult Get() => Ok(CefrLevels.LocalizedAll);
}

[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/tutor-profile")]
public class TutorProfileController : ControllerBase
{
    private readonly ITutorProfileService _service;

    public TutorProfileController(ITutorProfileService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(TutorProfileDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> Get()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetAsync(userId), Ok);
    }

    [HttpPut]
    [ProducesResponseType(typeof(TutorProfileDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Update([FromBody] UpdateTutorProfileRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.UpdateAsync(userId, request), Ok);
    }

    [HttpPut("availability")]
    [ProducesResponseType(typeof(TutorProfileDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> SetAvailability([FromBody] UpdateTutorAvailabilityRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.SetAvailabilityAsync(userId, request.IsAvailable), Ok);
    }

    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        return int.TryParse(User.FindFirst("uid")?.Value, out userId);
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> ok)
    {
        if (result.IsSuccess) return ok(result.Value!);
        var status = result.Error switch
        {
            ServiceErrorKind.NotFound => 404,
            ServiceErrorKind.Forbidden => 403,
            ServiceErrorKind.Conflict => 409,
            _ => 501
        };
        return StatusCode(status, new ProblemDetails
        {
            Title = status == 409 ? "Операция запрещена" : "Доступ запрещён",
            Detail = result.Detail,
            Status = status
        });
    }
}

[ApiController]
[Authorize(Roles = "Pupil")]
[Route("api/tutor-catalog")]
public class TutorCatalogController : ControllerBase
{
    private readonly ITutorProfileService _service;

    public TutorCatalogController(ITutorProfileService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<TutorCardDto>), 200)]
    public async Task<IActionResult> Get()
    {
        var result = await _service.GetCatalogAsync();
        return Ok(result.Value);
    }

    [HttpGet("{tutorId:int}")]
    [ProducesResponseType(typeof(TutorCardDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int tutorId)
    {
        var result = await _service.GetCatalogItemAsync(tutorId);
        return result.IsSuccess ? Ok(result.Value) : NotFound(result.Detail);
    }
}

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/tutor/assignments")]
public class TutorAssignmentsController : ControllerBase
{
    private readonly ITutorAssignmentService _service;

    public TutorAssignmentsController(ITutorAssignmentService service) => _service = service;

    [HttpPost("individual")]
    [ProducesResponseType(typeof(AssignmentDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> CreateIndividual([FromBody] CreateIndividualAssignmentRequest request)
    {
        if (!int.TryParse(User.FindFirst("uid")?.Value, out var userId))
        {
            return Unauthorized();
        }

        var result = await _service.CreateIndividualAsync(userId, request);
        if (result.IsSuccess)
        {
            return Created($"/api/assignments/{result.Value!.Id}", result.Value);
        }

        var status = result.Error switch
        {
            ServiceErrorKind.NotFound => 404,
            ServiceErrorKind.Forbidden => 403,
            ServiceErrorKind.Conflict => 409,
            _ => 501
        };
        return StatusCode(status, new ProblemDetails
        {
            Title = status == 409 ? "Операция запрещена" : "Не найдено",
            Detail = result.Detail,
            Status = status
        });
    }
}

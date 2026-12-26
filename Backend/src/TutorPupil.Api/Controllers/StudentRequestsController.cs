using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public class StudentRequestsController : ControllerBase
{
    private readonly IStudentRequestService _service;

    public StudentRequestsController(IStudentRequestService service) => _service = service;

    [HttpGet("student-requests")]
    [Authorize(Roles = "Pupil")]
    [ProducesResponseType(typeof(List<StudentRequestDto>), 200)]
    public async Task<IActionResult> GetMine()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetPupilRequestsAsync(userId), Ok);
    }

    [HttpPost("student-requests")]
    [Authorize(Roles = "Pupil")]
    [ProducesResponseType(typeof(StudentRequestDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Create([FromBody] CreateStudentRequestRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.CreateAsync(userId, request);
        return result.IsSuccess
            ? Created($"/api/student-requests/{result.Value!.Id}", result.Value)
            : FromResult(result);
    }

    [HttpGet("tutor/student-requests")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(List<StudentRequestDto>), 200)]
    public async Task<IActionResult> GetTutorRequests()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetTutorRequestsAsync(userId), Ok);
    }

    [HttpPost("student-requests/{id:int}/accept")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(StudentRequestDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Accept(int id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.AcceptAsync(userId, id), Ok);
    }

    [HttpPost("student-requests/{id:int}/decline")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(StudentRequestDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Decline(int id)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.DeclineAsync(userId, id), Ok);
    }

    [HttpGet("student-requests/by-conversation/{conversationId:int}")]
    [Authorize(Roles = "Tutor,Pupil")]
    [ProducesResponseType(typeof(StudentRequestDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetByConversation(int conversationId)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetByConversationAsync(userId, conversationId), Ok);
    }

    [HttpGet("pupil/tutors")]
    [Authorize(Roles = "Pupil")]
    [ProducesResponseType(typeof(List<ActiveTutorDto>), 200)]
    public async Task<IActionResult> GetMyTutors()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetMyTutorsAsync(userId), Ok);
    }

    [HttpPost("pupil/tutors/{tutorId:int}/end")]
    [Authorize(Roles = "Pupil")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> EndTutoring(int tutorId, [FromBody] EndTutoringRequest request)
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        var result = await _service.EndTutoringAsync(userId, tutorId, request.Reason);
        return result.IsSuccess ? NoContent() : FromResult(result);
    }

    [HttpGet("tutor/students")]
    [Authorize(Roles = "Tutor")]
    [ProducesResponseType(typeof(List<ActiveStudentDto>), 200)]
    public async Task<IActionResult> GetStudents()
    {
        if (!TryGetUserId(out var userId)) return Unauthorized();
        return FromResult(await _service.GetMyStudentsAsync(userId), Ok);
    }

    private bool TryGetUserId(out int userId)
    {
        userId = 0;
        return int.TryParse(User.FindFirst("uid")?.Value, out userId);
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> ok)
    {
        if (result.IsSuccess) return ok(result.Value!);
        return FromResult(result);
    }

    private IActionResult FromResult<T>(ServiceResult<T> result) => FromResult(result.Error, result.Detail);

    private IActionResult FromResult(ServiceResult result) => FromResult(result.Error, result.Detail);

    private IActionResult FromResult(ServiceErrorKind? error, string? detail)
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
            Title = status switch
            {
                404 => "Не найдено",
                403 => "Доступ запрещён",
                409 => "Операция запрещена",
                _ => "Метод не реализован"
            },
            Detail = detail,
            Status = status
        });
    }
}

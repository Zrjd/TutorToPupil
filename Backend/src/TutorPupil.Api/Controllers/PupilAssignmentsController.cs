using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Работа ученика с выданными упражнениями.</summary>
[ApiController]
[Authorize(Roles = "Pupil")]
[Route("api/pupil/assignments")]
public class PupilAssignmentsController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IPupilExerciseService _pupilExerciseService;

    public PupilAssignmentsController(IPupilExerciseService pupilExerciseService)
    {
        _pupilExerciseService = pupilExerciseService;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Выдачи упражнений текущего ученика.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PupilAssignmentListItemDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> GetAssignments()
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.GetAssignmentsAsync(userId.Value);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Выдача с содержимым упражнения.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PupilAssignmentDetailDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetAssignment(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.GetAssignmentAsync(userId.Value, id);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Берёт общедоступное упражнение из каталога.</summary>
    [HttpPost("public/{exerciseId:int}")]
    [ProducesResponseType(typeof(AssignmentDto), 201)]
    [ProducesResponseType(typeof(AssignmentDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> TakePublic(int exerciseId)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.TakePublicAsync(userId.Value, exerciseId);
        if (!result.IsSuccess)
        {
            return FromResult(result, _ => NoContent());
        }

        var value = result.Value!;
        return value.Created
            ? Created($"/api/pupil/assignments/{value.Assignment.Id}", value.Assignment)
            : Ok(value.Assignment);
    }

    /// <summary>Сдаёт попытку словарного упражнения.</summary>
    [HttpPost("{id:int}/submissions/vocabulary")]
    [ProducesResponseType(typeof(SubmissionResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> SubmitVocabulary(int id, [FromBody] SubmitVocabularyRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.SubmitVocabularyAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Сдаёт попытку упражнения с пропусками.</summary>
    [HttpPost("{id:int}/submissions/gap-fill")]
    [ProducesResponseType(typeof(SubmissionResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> SubmitGapFill(int id, [FromBody] SubmitGapFillRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.SubmitGapFillAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Сдаёт попытку упражнения на сборку предложения.</summary>
    [HttpPost("{id:int}/submissions/sentence-build")]
    [ProducesResponseType(typeof(SubmissionResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> SubmitSentenceBuild(
        int id,
        [FromBody] SubmitSentenceBuildRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.SubmitSentenceBuildAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Попытки ученика по одной выдаче.</summary>
    [HttpGet("{id:int}/submissions")]
    [ProducesResponseType(typeof(List<SubmissionResultDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetSubmissions(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.GetSubmissionsAsync(userId.Value, id);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Одна попытка ученика с проверенными ответами.</summary>
    [HttpGet("/api/pupil/submissions/{submissionId:int}")]
    [ProducesResponseType(typeof(SubmissionResultDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetSubmission(int submissionId)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _pupilExerciseService.GetSubmissionAsync(userId.Value, submissionId);
        return FromResult(result, value => Ok(value));
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromError(ServiceErrorKind error, string? detail)
    {
        var (status, title) = error switch
        {
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Не найдено"),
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
                Title = "Учётная запись не привязана к ученику",
                Detail = "Обратитесь к администратору, чтобы связать учётную запись с профилем ученика.",
                Status = 403
            });
}

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Работа преподавателя с упражнениями.</summary>
[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/exercises")]
public class ExercisesController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IExerciseService _exerciseService;

    public ExercisesController(IExerciseService exerciseService)
    {
        _exerciseService = exerciseService;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Упражнения текущего преподавателя.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<ExerciseDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> GetMine(
        [FromQuery] string? type,
        [FromQuery] bool includeArchived = false)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var exercises = await _exerciseService.GetByUserIdAsync(userId.Value, type, includeArchived);
        return Ok(exercises);
    }

    /// <summary>Упражнение с содержимым своего типа.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ExerciseDetailDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var exercise = await _exerciseService.GetDetailAsync(userId.Value, id);
        if (exercise is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Упражнение не найдено",
                Detail = $"Упражнение с ID {id} не существует или принадлежит другому преподавателю.",
                Status = 404
            });
        }

        return Ok(exercise);
    }

    /// <summary>Создаёт словарное упражнение.</summary>
    [HttpPost("vocabulary")]
    [ProducesResponseType(typeof(ExerciseDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> CreateVocabulary([FromBody] CreateVocabularyExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.CreateVocabularyAsync(userId.Value, request);
        return FromResult(result, CreatedExercise);
    }

    /// <summary>Создаёт упражнение с пропусками.</summary>
    [HttpPost("gap-fill")]
    [ProducesResponseType(typeof(ExerciseDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> CreateGapFill([FromBody] CreateGapFillExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var created = await _exerciseService.CreateGapFillAsync(userId.Value, request);
        return created is null ? AccountNotLinked() : CreatedExercise(created);
    }

    /// <summary>Создаёт упражнение на сборку предложения.</summary>
    [HttpPost("sentence-build")]
    [ProducesResponseType(typeof(ExerciseDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> CreateSentenceBuild([FromBody] CreateSentenceBuildExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var created = await _exerciseService.CreateSentenceBuildAsync(userId.Value, request);
        return created is null ? AccountNotLinked() : CreatedExercise(created);
    }

    /// <summary>Заменяет содержимое словарного упражнения.</summary>
    [HttpPut("vocabulary/{id:int}")]
    [ProducesResponseType(typeof(ExerciseDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> UpdateVocabulary(
        int id,
        [FromBody] CreateVocabularyExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.UpdateVocabularyAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Заменяет содержимое упражнения с пропусками.</summary>
    [HttpPut("gap-fill/{id:int}")]
    [ProducesResponseType(typeof(ExerciseDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> UpdateGapFill(
        int id,
        [FromBody] CreateGapFillExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.UpdateGapFillAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Заменяет содержимое упражнения на сборку предложения.</summary>
    [HttpPut("sentence-build/{id:int}")]
    [ProducesResponseType(typeof(ExerciseDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    [ProducesResponseType(typeof(ProblemDetails), 501)]
    public async Task<IActionResult> UpdateSentenceBuild(
        int id,
        [FromBody] CreateSentenceBuildExerciseRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.UpdateSentenceBuildAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Переносит упражнение в архив.</summary>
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

        var result = await _exerciseService.ArchiveAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Возвращает упражнение из архива.</summary>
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

        var result = await _exerciseService.UnarchiveAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Делает упражнение общедоступным.</summary>
    [HttpPost("{id:int}/publish")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Publish(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.PublishAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Снимает упражнение с публикации.</summary>
    [HttpPost("{id:int}/unpublish")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> Unpublish(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.UnpublishAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Проверяет ответы словарного упражнения без сохранения попытки.</summary>
    [HttpPost("{id:int}/test/vocabulary")]
    [ProducesResponseType(typeof(ExerciseTestResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> TestVocabulary(
        int id,
        [FromBody] SubmitVocabularyRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.TestVocabularyAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Проверяет ответы упражнения с пропусками без сохранения попытки.</summary>
    [HttpPost("{id:int}/test/gap-fill")]
    [ProducesResponseType(typeof(ExerciseTestResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> TestGapFill(
        int id,
        [FromBody] SubmitGapFillRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.TestGapFillAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Проверяет ответы упражнения на сборку без сохранения попытки.</summary>
    [HttpPost("{id:int}/test/sentence-build")]
    [ProducesResponseType(typeof(ExerciseTestResultDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    [ProducesResponseType(typeof(ProblemDetails), 409)]
    public async Task<IActionResult> TestSentenceBuild(
        int id,
        [FromBody] SubmitSentenceBuildRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _exerciseService.TestSentenceBuildAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    private IActionResult FromResult<T>(ServiceResult<T> result, Func<T, IActionResult> onSuccess) =>
        result.IsSuccess ? onSuccess(result.Value!) : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromResult(ServiceResult result) =>
        result.IsSuccess ? NoContent() : FromError(result.Error!.Value, result.Detail);

    private IActionResult FromError(ServiceErrorKind error, string? detail)
    {
        var (status, title) = error switch
        {
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Упражнение не найдено"),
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

    private IActionResult CreatedExercise(ExerciseDto created) =>
        Created($"/api/exercises/{created.Id}", created);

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

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

/// <summary>Словарь преподавателя: свои записи и общие записи базы.</summary>
[ApiController]
[Authorize(Roles = "Tutor")]
[Route("api/dictionary")]
public class DictionaryController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IDictionaryService _dictionaryService;

    public DictionaryController(IDictionaryService dictionaryService)
    {
        _dictionaryService = dictionaryService;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Доступные словарные записи с фильтрами.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<DictionaryEntryDto>), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> Get(
        [FromQuery] string? sourceLanguage = null,
        [FromQuery] string? targetLanguage = null,
        [FromQuery] string? query = null,
        [FromQuery] bool includeArchived = false,
        [FromQuery] string? scope = null,
        [FromQuery] int? limit = null)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _dictionaryService.GetAsync(
            userId.Value, sourceLanguage, targetLanguage, query, includeArchived, scope, limit);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Получает одну словарную запись по идентификатору.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(DictionaryEntryDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _dictionaryService.GetByIdAsync(userId.Value, id);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Создаёт словарную запись преподавателя.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(DictionaryEntryDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> Create([FromBody] CreateDictionaryEntryRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _dictionaryService.CreateAsync(userId.Value, request);
        return FromResult(result, value => Created($"/api/dictionary/{value.Id}", value));
    }

    /// <summary>Изменяет словарную запись преподавателя.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(DictionaryEntryDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateDictionaryEntryRequest request)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        var result = await _dictionaryService.UpdateAsync(userId.Value, id, request);
        return FromResult(result, value => Ok(value));
    }

    /// <summary>Переносит запись в архив.</summary>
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

        var result = await _dictionaryService.ArchiveAsync(userId.Value, id);
        return FromResult(result);
    }

    /// <summary>Возвращает запись из архива.</summary>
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

        var result = await _dictionaryService.UnarchiveAsync(userId.Value, id);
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
            ServiceErrorKind.NotFound => (StatusCodes.Status404NotFound, "Словарная запись не найдена"),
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

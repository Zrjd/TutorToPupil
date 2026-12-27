using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;

namespace TutorPupil.Api.Controllers;

/// <summary>Загрузка картинок слов и их публичная выдача по ключу.</summary>
[ApiController]
[Route("api/mediafiles")]
public class MediaFilesController : ControllerBase
{
    /// <summary>Claim that carries the account id. Added by AuthController.</summary>
    public const string UserIdClaim = "uid";

    private readonly IMediaFileService _mediaFiles;
    private readonly IValidator<UploadMediaFileRequest> _validator;

    public MediaFilesController(
        IMediaFileService mediaFiles,
        IValidator<UploadMediaFileRequest> validator)
    {
        _mediaFiles = mediaFiles;
        _validator = validator;
    }

    private int? CurrentUserId =>
        int.TryParse(User.FindFirstValue(UserIdClaim), out var id) ? id : null;

    /// <summary>Загружает картинку JPEG, PNG или WebP до 100 КБ.</summary>
    [HttpPost]
    [Authorize(Roles = "Tutor")]
    [RequestSizeLimit(256 * 1024)]
    [ProducesResponseType(typeof(MediaFileDto), 201)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId;
        if (userId is null)
        {
            return AccountNotLinked();
        }

        Stream stream = file is null ? Stream.Null : file.OpenReadStream();
        await using (stream)
        {
            var request = new UploadMediaFileRequest(
                file?.FileName ?? string.Empty,
                file?.ContentType ?? string.Empty,
                file?.Length ?? 0,
                stream);

            var validation = await _validator.ValidateAsync(request, cancellationToken);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }

                return ValidationProblem(ModelState);
            }

            var result = await _mediaFiles.UploadImageAsync(userId.Value, request, cancellationToken);
            if (result.IsSuccess)
            {
                var value = result.Value!;
                return Created(MediaFilePaths.PublicFile(value.StorageKey), value);
            }

            if (result.Error == ServiceErrorKind.NotFound)
            {
                return NotFound(Problem(StatusCodes.Status404NotFound, "Файл не найден", result.Detail));
            }

            if (result.Error == ServiceErrorKind.Forbidden)
            {
                return AccountNotLinked();
            }

            ModelState.AddModelError("file", result.Detail ?? "Не удалось загрузить картинку.");
            return ValidationProblem(ModelState);
        }
    }

    /// <summary>Отдаёт загруженную картинку по непредсказуемому ключу без токена.</summary>
    [AllowAnonymous]
    [HttpGet("{storageKey}")]
    [ProducesResponseType(typeof(FileStreamResult), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> GetImage(string storageKey, CancellationToken cancellationToken)
    {
        var result = await _mediaFiles.GetImageAsync(storageKey, cancellationToken);
        if (!result.IsSuccess)
        {
            return NotFound(Problem(StatusCodes.Status404NotFound, "Файл не найден", result.Detail));
        }

        var content = result.Value!;
        Response.Headers.CacheControl = "public,max-age=31536000,immutable";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(content.Content, content.ContentType);
    }

    private static ProblemDetails Problem(int status, string title, string? detail) =>
        new()
        {
            Status = status,
            Title = title,
            Detail = detail
        };

    private IActionResult AccountNotLinked() =>
        StatusCode(
            StatusCodes.Status403Forbidden,
            Problem(
                StatusCodes.Status403Forbidden,
                "Учётная запись не привязана к преподавателю",
                "Обратитесь к администратору, чтобы связать учётную запись с профилем преподавателя."));
}

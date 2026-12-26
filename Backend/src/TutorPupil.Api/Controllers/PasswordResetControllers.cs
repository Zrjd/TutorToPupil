using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class PasswordResetController : ControllerBase
{
    private readonly IPasswordResetService _service;
    private readonly IWebHostEnvironment _environment;

    public PasswordResetController(IPasswordResetService service, IWebHostEnvironment environment)
    {
        _service = service;
        _environment = environment;
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("forgot-password")]
    [ProducesResponseType(typeof(ForgotPasswordResponse), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<IActionResult> Forgot([FromBody] ForgotPasswordRequest request)
    {
        var response = await _service.ForgotAsync(request.Email, _environment.IsDevelopment());
        return Ok(response);
    }

    [AllowAnonymous]
    [EnableRateLimiting("password-reset")]
    [HttpPost("reset-password")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 400)]
    public async Task<IActionResult> Reset([FromBody] ResetPasswordRequest request)
    {
        var result = await _service.ResetAsync(request);
        if (result.IsSuccess)
        {
            return NoContent();
        }

        return BadRequest(new ProblemDetails
        {
            Title = "Не удалось изменить пароль",
            Detail = result.Detail,
            Status = 400
        });
    }
}

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/password-reset-requests")]
public class AdminPasswordResetsController : ControllerBase
{
    private readonly IPasswordResetService _service;

    public AdminPasswordResetsController(IPasswordResetService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(List<PasswordResetJournalDto>), 200)]
    public async Task<IActionResult> Get([FromQuery] int page = 1, [FromQuery] int pageSize = 50) =>
        Ok(await _service.GetJournalAsync(page, pageSize));
}

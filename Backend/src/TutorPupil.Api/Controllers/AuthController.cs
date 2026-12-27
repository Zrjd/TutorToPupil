using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using TutorPupil.Api.Configuration;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Resources;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<UserEntity> _userManager;
    private readonly SignInManager<UserEntity> _signInManager;
    private readonly JwtOptions _jwt;
    private readonly IdentityOptions _identityOptions;
    private readonly IUserProfileService _profiles;
    private readonly IAccountService _accounts;

    public AuthController(
        UserManager<UserEntity> userManager,
        SignInManager<UserEntity> signInManager,
        IOptions<JwtOptions> jwtOptions,
        IOptions<IdentityOptions> identityOptions,
        IUserProfileService profiles,
        IAccountService accounts)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _jwt = jwtOptions.Value;
        _identityOptions = identityOptions.Value;
        _profiles = profiles;
        _accounts = accounts;
    }

    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _accounts.RegisterAsync(
            request.Email, request.Password, request.FullName, request.Role);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return ValidationProblem(ModelState);
        }

        return Ok(new { Message = ApiText.Get("Пользователь успешно зарегистрирован") });
    }

    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(CurrentUserDto), 200)]
    [ProducesResponseType(typeof(ProblemDetails), 403)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> Me()
    {
        if (!int.TryParse(User.FindFirstValue("uid"), out var userId))
        {
            return Forbid();
        }

        var result = await _profiles.GetCurrentAsync(userId);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        var status = result.Error == ServiceErrorKind.NotFound
            ? StatusCodes.Status404NotFound
            : StatusCodes.Status403Forbidden;
        return StatusCode(status, new ProblemDetails
        {
            Title = "Профиль недоступен",
            Detail = result.Detail,
            Status = status
        });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return InvalidCredentials();

        var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
        if (!result.Succeeded)
            return InvalidCredentials();

        if (string.IsNullOrWhiteSpace(user.PreferredUiLanguage))
        {
            user.PreferredUiLanguage = TutorPupil.Application.Resources.UiLanguages.FromCultureName(
                System.Globalization.CultureInfo.CurrentUICulture.Name);
            await _userManager.UpdateAsync(user);
        }

        var token = GenerateJwtToken(user);
        return Ok(new { Token = token });
    }

    [Authorize]
    [HttpPut("me/language")]
    [ProducesResponseType(typeof(CurrentUserDto), 200)]
    [ProducesResponseType(typeof(ValidationProblemDetails), 400)]
    [ProducesResponseType(typeof(ProblemDetails), 404)]
    public async Task<IActionResult> UpdateLanguage([FromBody] UpdateUiLanguageRequest request)
    {
        if (!int.TryParse(User.FindFirstValue("uid"), out var userId))
        {
            return Forbid();
        }

        var result = await _profiles.UpdateLanguageAsync(userId, request.Language);
        if (result.IsSuccess)
        {
            return Ok(result.Value);
        }

        if (result.Error == ServiceErrorKind.NotFound)
        {
            return NotFound(new ProblemDetails
            {
                Title = ApiText.Get("Пользователь не найден."),
                Detail = result.Detail,
                Status = StatusCodes.Status404NotFound
            });
        }

        return BadRequest(new ProblemDetails
        {
            Title = ApiText.Get("Язык интерфейса не поддерживается."),
            Detail = result.Detail,
            Status = StatusCodes.Status400BadRequest
        });
    }

    /// <summary>Единый ответ для неверного email или пароля.</summary>
    private IActionResult InvalidCredentials()
    {
        var message = AuthMessages.Get(AuthMessages.Keys.CredentialsInvalid);
        ModelState.AddModelError("form", message);
        return ValidationProblem(new ValidationProblemDetails(ModelState)
        {
            Detail = message,
            Status = StatusCodes.Status400BadRequest
        });
    }

    /// <summary>Переводит ошибки Identity в ключи полей формы.</summary>
    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var (field, key, args) = MapIdentityError(error.Code);
            ModelState.AddModelError(field, AuthMessages.Get(key, args));
        }
    }

    private (string Field, string Key, object?[] Args) MapIdentityError(string code) => code switch
    {
        nameof(IdentityErrorDescriber.DuplicateEmail) => ("email", AuthMessages.Keys.EmailTaken, []),
        nameof(IdentityErrorDescriber.DuplicateUserName) => ("email", AuthMessages.Keys.EmailTaken, []),
        nameof(IdentityErrorDescriber.InvalidEmail) => ("email", AuthMessages.Keys.EmailInvalid, []),
        nameof(IdentityErrorDescriber.InvalidUserName) => ("email", AuthMessages.Keys.EmailInvalid, []),
        nameof(IdentityErrorDescriber.PasswordTooShort) => ("password", AuthMessages.Keys.PasswordTooShort, [_identityOptions.Password.RequiredLength]),
        nameof(IdentityErrorDescriber.PasswordRequiresUpper) => ("password", AuthMessages.Keys.PasswordRequiresUpper, []),
        nameof(IdentityErrorDescriber.PasswordRequiresLower) => ("password", AuthMessages.Keys.PasswordRequiresLower, []),
        nameof(IdentityErrorDescriber.PasswordRequiresDigit) => ("password", AuthMessages.Keys.PasswordRequiresDigit, []),
        nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => ("password", AuthMessages.Keys.PasswordRequiresNonAlphanumeric, []),
        _ => ("form", AuthMessages.Keys.RegistrationFailed, [])
    };

    private string GenerateJwtToken(UserEntity user)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Email!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Name, user.FullName ?? user.Email!),
            new Claim(ClaimTypes.Role, user.Role),
            new Claim("uid", user.Id.ToString()),
            new Claim("securityStamp", user.SecurityStamp ?? string.Empty)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Issuer,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

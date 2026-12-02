using System.ComponentModel.DataAnnotations;

namespace TutorPupil.Api.Configuration;

/// <summary>JWT signing and validation settings bound from the <c>Jwt</c> section.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Secret used to sign and validate tokens.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "Jwt:Key обязателен.")]
    [MinLength(32, ErrorMessage = "Jwt:Key должен быть не короче 32 символов.")]
    public string Key { get; set; } = string.Empty;

    /// <summary>Issuer and audience written into issued tokens.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "Jwt:Issuer обязателен.")]
    public string Issuer { get; set; } = string.Empty;
}

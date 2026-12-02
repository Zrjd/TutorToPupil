using System.ComponentModel.DataAnnotations;
using TutorPupil.Api.Configuration;

namespace TutorPupil.Api.Tests;

public class JwtConfigurationTests
{
    [Theory]
    [InlineData("", "TutorPupilApi")]
    [InlineData("short", "TutorPupilApi")]
    [InlineData("YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!", "")]
    public void Invalid_settings_are_rejected(string key, string issuer)
    {
        var options = new JwtOptions { Key = key, Issuer = issuer };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            options, new ValidationContext(options), results, validateAllProperties: true);

        Assert.False(valid);
    }

    [Fact]
    public void Valid_settings_pass_validation()
    {
        var options = new JwtOptions
        {
            Key = "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLong!",
            Issuer = "TutorPupilApi"
        };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            options, new ValidationContext(options), results, validateAllProperties: true);

        Assert.True(valid);
    }
}

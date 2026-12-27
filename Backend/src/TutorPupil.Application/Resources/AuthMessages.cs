using System.Globalization;
using System.Resources;

namespace TutorPupil.Application.Resources;

/// <summary>
/// Тексты ошибок авторизации. Читаются из <c>AuthMessages.resx</c>, поэтому
/// строки не дублируются в контроллерах и валидаторах.
/// </summary>
public static class AuthMessages
{
    private static readonly ResourceManager Resources = new(
        "TutorPupil.Application.Resources.AuthMessages",
        typeof(AuthMessages).Assembly);

    /// <summary>Ключи ресурсов. Опечатка в имени ловится компилятором.</summary>
    public static class Keys
    {
        public const string EmailRequired = nameof(EmailRequired);
        public const string EmailInvalid = nameof(EmailInvalid);
        public const string PasswordRequired = nameof(PasswordRequired);
        public const string PasswordTooShort = nameof(PasswordTooShort);
        public const string PasswordRequiresUpper = nameof(PasswordRequiresUpper);
        public const string PasswordRequiresLower = nameof(PasswordRequiresLower);
        public const string PasswordRequiresDigit = nameof(PasswordRequiresDigit);
        public const string PasswordRequiresNonAlphanumeric = nameof(PasswordRequiresNonAlphanumeric);
        public const string FullNameRequired = nameof(FullNameRequired);
        public const string FullNameTooLong = nameof(FullNameTooLong);
        public const string RoleInvalid = nameof(RoleInvalid);
        public const string EmailTaken = nameof(EmailTaken);
        public const string CredentialsInvalid = nameof(CredentialsInvalid);
        public const string RegistrationFailed = nameof(RegistrationFailed);
    }

    /// <summary>Текст по ключу. Подставляет <paramref name="args"/> через <see cref="string.Format(string, object?[])"/>.</summary>
    public static string Get(string key, params object?[] args)
    {
        var culture = CultureInfo.CurrentUICulture;
        var template = Resources.GetString(key, culture)
            ?? Resources.GetString(key, CultureInfo.GetCultureInfo("ru"))
            ?? key;

        return args.Length == 0 ? template : string.Format(culture, template, args);
    }
}

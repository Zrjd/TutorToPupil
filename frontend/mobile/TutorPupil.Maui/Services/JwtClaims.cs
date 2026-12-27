using System.Text.Json;

namespace TutorPupil.Maui.Services;

/// <summary>Чтение утверждений из JWT без проверки подписи.</summary>
public static class JwtClaims
{
    public static string? Read(string? token, params string[] claimNames)
    {
        var payload = ReadPayload(token);
        if (payload is null) return null;

        foreach (var name in claimNames)
        {
            if (payload.Value.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
                return value.GetString();
        }

        return null;
    }

    public static string? ReadRole(string? token) =>
        Read(token, "role", "http://schemas.microsoft.com/ws/2008/06/identity/claims/role");

    public static string? ReadEmail(string? token) =>
        Read(token, "sub", "email", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress");

    public static string? ReadName(string? token) =>
        Read(token, "unique_name", "name", "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name");

    public static int ReadUserId(string? token) =>
        int.TryParse(Read(token, "uid", "nameid",
            "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"), out var id)
            ? id
            : 0;

    private static JsonElement? ReadPayload(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var parts = token.Split('.');
        if (parts.Length < 2) return null;

        try
        {
            var bytes = Base64UrlDecode(parts[1]);
            using var doc = JsonDocument.Parse(bytes);
            return doc.RootElement.Clone();
        }
        catch
        {
            return null;
        }
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var text = value.Replace('-', '+').Replace('_', '/');
        switch (text.Length % 4)
        {
            case 2: text += "=="; break;
            case 3: text += "="; break;
        }

        return Convert.FromBase64String(text);
    }
}

using Microsoft.AspNetCore.Components;

namespace TutorPupil.Web.Client.Services;

public static class NavigationManagerExtensions
{
    public static string GetUriQuery(this NavigationManager nav, string key)
    {
        var query = new Uri(nav.Uri).Query.TrimStart('?');
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            if (parts.Length == 2 && Uri.UnescapeDataString(parts[0]) == key)
                return Uri.UnescapeDataString(parts[1]);
        }
        return string.Empty;
    }
}

namespace TutorPupil.Application.Services
{
    /// <summary>Публичные пути файлов, загруженных в хранилище медиа.</summary>
    public static class MediaFilePaths
    {
        public const string PublicRoute = "/api/mediafiles";

        public static string PublicFile(string storageKey) =>
            $"{PublicRoute}/{Uri.EscapeDataString(storageKey)}";
    }
}

using System.ComponentModel.DataAnnotations;

namespace TutorPupil.Infrastructure.Configuration
{
    /// <summary>Настройки локального хранилища загруженных картинок.</summary>
    public sealed class MediaStorageOptions
    {
        public const string SectionName = "MediaStorage";

        /// <summary>Корневая папка для файлов медиа; относительный путь считается от каталога приложения.</summary>
        [Required]
        public string RootPath { get; set; } = "media";
    }
}

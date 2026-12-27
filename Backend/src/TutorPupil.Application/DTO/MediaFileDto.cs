namespace TutorPupil.Application.DTO
{
    /// <summary>Метаданные загруженного файла; сами байты хранятся отдельно.</summary>
    /// <param name="Id">Идентификатор файла.</param>
    /// <param name="TutorId">Идентификатор преподавателя, загрузившего файл.</param>
    /// <param name="StorageKey">Относительный путь или ключ объекта в хранилище.</param>
    /// <param name="ContentType">MIME-тип содержимого.</param>
    /// <param name="SizeBytes">Размер файла в байтах.</param>
    /// <param name="OriginalFileName">Исходное имя файла.</param>
    /// <param name="CreatedAt">Время загрузки в UTC.</param>
    /// <param name="ImageUrl">Публичный путь для показа файла.</param>
    public record MediaFileDto(
        int Id,
        int TutorId,
        string StorageKey,
        string ContentType,
        long SizeBytes,
        string OriginalFileName,
        DateTime CreatedAt,
        string? ImageUrl = null
    );
}

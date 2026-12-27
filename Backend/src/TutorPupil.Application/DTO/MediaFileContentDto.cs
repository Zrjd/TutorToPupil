namespace TutorPupil.Application.DTO
{
    /// <summary>Содержимое загруженной картинки для отдачи по публичному ключу.</summary>
    /// <param name="Content">Поток файла; владелец потока — получатель результата.</param>
    /// <param name="ContentType">Проверенный MIME-тип картинки.</param>
    /// <param name="SizeBytes">Размер файла в байтах.</param>
    /// <param name="OriginalFileName">Исходное имя файла.</param>
    public sealed record MediaFileContentDto(
        Stream Content,
        string ContentType,
        long SizeBytes,
        string OriginalFileName);
}

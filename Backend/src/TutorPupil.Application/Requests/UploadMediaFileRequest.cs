namespace TutorPupil.Application.Requests
{
    /// <summary>Запрос на загрузку небольшой картинки слова.</summary>
    /// <param name="OriginalFileName">Исходное имя файла.</param>
    /// <param name="ContentType">MIME-тип из HTTP-запроса; фактический тип определяется по содержимому.</param>
    /// <param name="SizeBytes">Заявленный размер файла в байтах.</param>
    /// <param name="Content">Поток с содержимым файла.</param>
    public sealed record UploadMediaFileRequest(
        string OriginalFileName,
        string ContentType,
        long SizeBytes,
        Stream Content);
}

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Application.Validators;
using TutorPupil.Infrastructure.Configuration;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data
{
    public class MediaFileRepository : IMediaFileService
    {
        private const int BufferSize = 8192;

        private readonly AppDbContext _db;
        private readonly MediaStorageOptions _options;

        public MediaFileRepository(AppDbContext db, IOptions<MediaStorageOptions> options)
        {
            _db = db;
            _options = options.Value;
        }

        public async Task<List<MediaFileDto>> GetAllAsync()
        {
            var files = await _db.MediaFiles
                .AsNoTracking()
                .ToListAsync();
            return files.Select(Map).ToList();
        }

        public async Task<MediaFileDto?> GetByIdAsync(int id)
        {
            var m = await _db.MediaFiles.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            return m is null ? null : Map(m);
        }

        public async Task<MediaFileDto> CreateAsync(int tutorId, string storageKey, string contentType, long sizeBytes, string originalFileName, DateTime createdAt)
        {
            var entity = new MediaFileEntity
            {
                TutorId = tutorId,
                StorageKey = storageKey,
                ContentType = contentType,
                SizeBytes = sizeBytes,
                OriginalFileName = originalFileName,
                CreatedAt = createdAt
            };
            _db.MediaFiles.Add(entity);
            await _db.SaveChangesAsync();
            return Map(entity);
        }

        public async Task<ServiceResult<MediaFileDto>> UploadImageAsync(
            int userId,
            UploadMediaFileRequest request,
            CancellationToken cancellationToken = default)
        {
            var tutorId = await _db.Tutors
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .Select(t => (int?)t.Id)
                .FirstOrDefaultAsync(cancellationToken);
            if (tutorId is null)
            {
                return ServiceResult<MediaFileDto>.Forbidden(
                    "Учётная запись не привязана к преподавателю.");
            }

            var bytes = await ReadBoundedAsync(request.Content, cancellationToken);
            if (bytes is null)
            {
                return ServiceResult<MediaFileDto>.BadRequest(
                    "Размер файла не должен превышать 100 КБ.");
            }

            if (bytes.Length == 0)
            {
                return ServiceResult<MediaFileDto>.BadRequest("Файл пустой.");
            }

            var contentType = DetectImageContentType(bytes);
            if (contentType is null)
            {
                return ServiceResult<MediaFileDto>.BadRequest(
                    "Поддерживаются только изображения JPEG, PNG и WebP.");
            }

            var originalFileName = NormalizeFileName(request.OriginalFileName);
            if (originalFileName.Length == 0)
            {
                return ServiceResult<MediaFileDto>.BadRequest("Имя файла обязательно.");
            }

            var storageKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
            var root = GetStorageRoot();
            Directory.CreateDirectory(root);
            var path = Path.Combine(root, storageKey);

            await using (var file = new FileStream(
                path, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true))
            {
                await file.WriteAsync(bytes, cancellationToken);
            }

            try
            {
                var entity = new MediaFileEntity
                {
                    TutorId = tutorId.Value,
                    StorageKey = storageKey,
                    ContentType = contentType,
                    SizeBytes = bytes.Length,
                    OriginalFileName = originalFileName,
                    CreatedAt = DateTime.UtcNow
                };
                _db.MediaFiles.Add(entity);
                await _db.SaveChangesAsync(cancellationToken);
                return ServiceResult<MediaFileDto>.Ok(Map(entity));
            }
            catch
            {
                TryDelete(path);
                throw;
            }
        }

        public async Task<ServiceResult<MediaFileContentDto>> GetImageAsync(
            string storageKey,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(storageKey))
            {
                return ServiceResult<MediaFileContentDto>.NotFound("Файл не найден.");
            }

            var media = await _db.MediaFiles
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.StorageKey == storageKey, cancellationToken);
            if (media is null || !MediaImageRules.IsAllowedContentType(media.ContentType))
            {
                return ServiceResult<MediaFileContentDto>.NotFound("Файл не найден.");
            }

            var root = GetStorageRoot();
            var path = Path.GetFullPath(Path.Combine(root, media.StorageKey));
            var relative = Path.GetRelativePath(root, path);
            if (relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative))
            {
                return ServiceResult<MediaFileContentDto>.NotFound("Файл не найден.");
            }

            try
            {
                var stream = new FileStream(
                    path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize,
                    FileOptions.Asynchronous | FileOptions.SequentialScan);
                return ServiceResult<MediaFileContentDto>.Ok(
                    new MediaFileContentDto(stream, media.ContentType, media.SizeBytes, media.OriginalFileName));
            }
            catch (FileNotFoundException)
            {
                return ServiceResult<MediaFileContentDto>.NotFound("Файл не найден.");
            }
            catch (DirectoryNotFoundException)
            {
                return ServiceResult<MediaFileContentDto>.NotFound("Файл не найден.");
            }
        }

        private string GetStorageRoot()
        {
            var configured = string.IsNullOrWhiteSpace(_options.RootPath)
                ? "media"
                : _options.RootPath;
            return Path.IsPathRooted(configured)
                ? Path.GetFullPath(configured)
                : Path.GetFullPath(configured, AppContext.BaseDirectory);
        }

        private static async Task<byte[]?> ReadBoundedAsync(Stream stream, CancellationToken cancellationToken)
        {
            using var buffer = new MemoryStream();
            var chunk = new byte[BufferSize];
            long total = 0;

            while (true)
            {
                var read = await stream.ReadAsync(chunk, cancellationToken);
                if (read == 0)
                {
                    return buffer.ToArray();
                }

                total += read;
                if (total > MediaImageRules.MaxBytes)
                {
                    return null;
                }

                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
            }
        }

        private static string? DetectImageContentType(ReadOnlySpan<byte> bytes)
        {
            if (bytes.Length >= 3
                && bytes[0] == 0xFF
                && bytes[1] == 0xD8
                && bytes[2] == 0xFF)
            {
                return "image/jpeg";
            }

            ReadOnlySpan<byte> png = stackalloc byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
            if (bytes.StartsWith(png))
            {
                return "image/png";
            }

            if (bytes.Length >= 12
                && bytes[..4].SequenceEqual("RIFF"u8)
                && bytes.Slice(8, 4).SequenceEqual("WEBP"u8))
            {
                return "image/webp";
            }

            return null;
        }

        private static string NormalizeFileName(string? fileName)
        {
            var safe = Path.GetFileName(fileName ?? string.Empty).Trim();
            return safe.Length > 260 ? safe[..260] : safe;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
                // Best-effort cleanup: the original database error is rethrown by the caller.
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort cleanup: the original database error is rethrown by the caller.
            }
        }

        private static MediaFileDto Map(MediaFileEntity m) =>
            new(m.Id, m.TutorId, m.StorageKey, m.ContentType, m.SizeBytes, m.OriginalFileName, m.CreatedAt,
                MediaFilePaths.PublicFile(m.StorageKey));
    }
}

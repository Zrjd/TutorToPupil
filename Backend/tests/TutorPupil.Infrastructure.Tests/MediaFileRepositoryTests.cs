using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Configuration;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public sealed class MediaFileRepositoryTests : IDisposable
{
    private const int UserId = 7;
    private const int MaxBytes = 100 * 1024;

    private static readonly byte[] PngBytes =
        { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03 };

    private static readonly byte[] JpegBytes =
        { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46 };

    private static readonly byte[] WebpBytes =
        { 0x52, 0x49, 0x46, 0x46, 0x10, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50, 0x01 };

    private readonly string _root =
        Path.Combine(Path.GetTempPath(), "tutorpupil-media-tests-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, recursive: true);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private async Task<(AppDbContext Db, MediaFileRepository Repository, TutorEntity Tutor)> CreateAsync()
    {
        var db = TestDbContextFactory.Create();
        var tutor = new TutorEntity { Name = "Anna", Subject = "English", UserId = UserId };
        db.Tutors.Add(tutor);
        await db.SaveChangesAsync();

        var repository = new MediaFileRepository(
            db, Options.Create(new MediaStorageOptions { RootPath = _root }));
        return (db, repository, tutor);
    }

    [Fact]
    public async Task UploadImageAsync_stores_png_metadata_file_and_public_url()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        using var stream = new MemoryStream(PngBytes);
        var result = await repository.UploadImageAsync(
            UserId,
            new UploadMediaFileRequest("cat.png", "application/octet-stream", PngBytes.Length, stream));

        Assert.True(result.IsSuccess);
        var value = result.Value!;
        Assert.Equal(tutor.Id, value.TutorId);
        Assert.Equal("image/png", value.ContentType);
        Assert.Equal(PngBytes.Length, value.SizeBytes);
        Assert.Equal("cat.png", value.OriginalFileName);
        Assert.Equal(MediaFilePaths.PublicFile(value.StorageKey), value.ImageUrl);
        Assert.True(File.Exists(Path.Combine(_root, value.StorageKey)));
        Assert.Equal(PngBytes, await File.ReadAllBytesAsync(Path.Combine(_root, value.StorageKey)));
        Assert.Single(await _db.MediaFiles.ToListAsync());

        var content = await repository.GetImageAsync(value.StorageKey);
        Assert.True(content.IsSuccess);
        await using var body = content.Value!.Content;
        using var read = new MemoryStream();
        await body.CopyToAsync(read);
        Assert.Equal(PngBytes, read.ToArray());
        Assert.Equal("image/png", content.Value.ContentType);
    }

    [Theory]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("image/webp")]
    public async Task UploadImageAsync_detects_each_supported_format_by_magic_bytes(string expected)
    {
        var bytes = expected switch
        {
            "image/jpeg" => JpegBytes,
            "image/png" => PngBytes,
            _ => WebpBytes
        };
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        using var stream = new MemoryStream(bytes);
        var result = await repository.UploadImageAsync(
            UserId,
            new UploadMediaFileRequest("image.bin", "application/octet-stream", bytes.Length, stream));

        Assert.True(result.IsSuccess);
        Assert.Equal(expected, result.Value!.ContentType);
    }

    [Fact]
    public async Task UploadImageAsync_accepts_exactly_100_kb()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var bytes = new byte[MaxBytes];
        PngBytes.CopyTo(bytes, 0);
        using var stream = new MemoryStream(bytes);
        var result = await repository.UploadImageAsync(
            UserId,
            new UploadMediaFileRequest("big.png", "image/png", bytes.Length, stream));

        Assert.True(result.IsSuccess);
        Assert.Equal(MaxBytes, result.Value!.SizeBytes);
    }

    [Fact]
    public async Task UploadImageAsync_rejects_file_larger_than_100_kb()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var bytes = new byte[MaxBytes + 1];
        PngBytes.CopyTo(bytes, 0);
        using var stream = new MemoryStream(bytes);
        var result = await repository.UploadImageAsync(
            UserId,
            new UploadMediaFileRequest("big.png", "image/png", bytes.Length, stream));

        Assert.Equal(ServiceErrorKind.BadRequest, result.Error);
        Assert.Empty(await _db.MediaFiles.ToListAsync());
        Assert.False(Directory.Exists(_root) && Directory.EnumerateFiles(_root).Any());
    }

    [Fact]
    public async Task UploadImageAsync_rejects_unsupported_content()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var bytes = System.Text.Encoding.UTF8.GetBytes("not an image at all");
        using var stream = new MemoryStream(bytes);
        var result = await repository.UploadImageAsync(
            UserId,
            new UploadMediaFileRequest("note.txt", "text/plain", bytes.Length, stream));

        Assert.Equal(ServiceErrorKind.BadRequest, result.Error);
        Assert.Empty(await _db.MediaFiles.ToListAsync());
    }

    [Fact]
    public async Task UploadImageAsync_rejects_account_without_tutor()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        using var stream = new MemoryStream(PngBytes);
        var result = await repository.UploadImageAsync(
            999,
            new UploadMediaFileRequest("cat.png", "image/png", PngBytes.Length, stream));

        Assert.Equal(ServiceErrorKind.Forbidden, result.Error);
        Assert.Empty(await _db.MediaFiles.ToListAsync());
    }

    [Fact]
    public async Task GetImageAsync_returns_not_found_for_unknown_key()
    {
        var (db, repository, _) = await CreateAsync();
        await using var _db = db;

        var result = await repository.GetImageAsync("missing-key");

        Assert.Equal(ServiceErrorKind.NotFound, result.Error);
    }

    [Fact]
    public async Task GetImageAsync_rejects_storage_key_escaping_root()
    {
        var (db, repository, tutor) = await CreateAsync();
        await using var _db = db;

        _db.MediaFiles.Add(new MediaFileEntity
        {
            TutorId = tutor.Id,
            StorageKey = "../outside.png",
            ContentType = "image/png",
            SizeBytes = PngBytes.Length,
            OriginalFileName = "outside.png",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();

        var result = await repository.GetImageAsync("../outside.png");

        Assert.Equal(ServiceErrorKind.NotFound, result.Error);
    }
}

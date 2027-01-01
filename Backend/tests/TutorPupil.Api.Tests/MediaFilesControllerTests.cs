using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPupil.Infrastructure.Data;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Api.Tests;

public class MediaFilesControllerTests : IClassFixture<ApiFactory>
{
    private const int UserId = 1;
    private const int MaxBytes = 100 * 1024;

    private static readonly byte[] PngBytes =
        { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x01, 0x02, 0x03 };

    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public MediaFilesControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        SeedLinkedTutor();
    }

    private void SeedLinkedTutor()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Tutors.Any(t => t.UserId == UserId))
        {
            return;
        }

        db.Tutors.Add(new TutorEntity { Name = "Test Tutor", Subject = "English", UserId = UserId });
        db.SaveChanges();
    }

    [Fact]
    public async Task Upload_without_token_returns_401()
    {
        using var form = CreateForm(PngBytes, "cat.png");

        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Upload_with_pupil_role_returns_403()
    {
        Authorize("Pupil");

        using var form = CreateForm(PngBytes, "cat.png");
        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Upload_without_linked_tutor_returns_403()
    {
        Authorize("Tutor", 999);

        using var form = CreateForm(PngBytes, "cat.png");
        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Upload_valid_png_returns_201_and_is_publicly_available()
    {
        Authorize("Tutor");

        using var form = CreateForm(PngBytes, "cat.png");
        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();
        var storageKey = created.GetProperty("storageKey").GetString();
        var imageUrl = created.GetProperty("imageUrl").GetString();
        Assert.True(id > 0);
        Assert.False(string.IsNullOrWhiteSpace(storageKey));
        Assert.Equal($"/api/mediafiles/{storageKey}", imageUrl);
        Assert.Equal("image/png", created.GetProperty("contentType").GetString());

        var anonymous = _factory.CreateClient();
        var download = await anonymous.GetAsync(imageUrl);
        Assert.Equal(HttpStatusCode.OK, download.StatusCode);
        Assert.Equal("image/png", download.Content.Headers.ContentType?.MediaType);
        Assert.Equal(PngBytes, await download.Content.ReadAsByteArrayAsync());

        var exerciseResponse = await _client.PostAsJsonAsync("/api/exercises/vocabulary", new
        {
            title = "Uploaded picture",
            items = new[]
            {
                new
                {
                    word = "cat",
                    translations = new[] { "кошка" },
                    imageMediaFileId = id,
                    externalImageUrl = (string?)null
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, exerciseResponse.StatusCode);
        var exercise = await exerciseResponse.Content.ReadFromJsonAsync<JsonElement>();
        var exerciseId = exercise.GetProperty("id").GetInt32();

        var detail = await _client.GetFromJsonAsync<JsonElement>($"/api/exercises/{exerciseId}");
        var item = detail.GetProperty("vocabularyItems")[0];
        Assert.Equal(id, item.GetProperty("imageMediaFileId").GetInt32());
        Assert.Equal(imageUrl, item.GetProperty("imageUrl").GetString());
    }

    [Fact]
    public async Task Upload_larger_than_100_kb_returns_400_validation_errors()
    {
        Authorize("Tutor");
        var bytes = new byte[MaxBytes + 1];
        PngBytes.CopyTo(bytes, 0);

        using var form = CreateForm(bytes, "big.png");
        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.Contains("100 KB", body);
    }

    [Fact]
    public async Task Upload_non_image_returns_400_validation_errors()
    {
        Authorize("Tutor");
        var bytes = "plain text"u8.ToArray();

        using var form = CreateForm(bytes, "note.txt", "text/plain");
        var response = await _client.PostAsync("/api/mediafiles", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(body);
        Assert.True(doc.RootElement.TryGetProperty("errors", out var errors));
        Assert.Contains("JPEG", body);
    }

    [Fact]
    public async Task Get_unknown_storage_key_returns_404()
    {
        var response = await _client.GetAsync("/api/mediafiles/unknown-key");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static MultipartFormDataContent CreateForm(
        byte[] bytes,
        string fileName,
        string contentType = "image/png")
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return form;
    }

    private void Authorize(string role, int userId = UserId)
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestJwt.Create(role, userId));
    }
}

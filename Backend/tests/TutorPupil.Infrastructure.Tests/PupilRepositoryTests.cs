using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Infrastructure.Tests;

public class PupilRepositoryTests
{
    [Fact]
    public async Task CreateAsync_persists_pupil_and_returns_dto()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new PupilRepository(db);

        var created = await repository.CreateAsync("Ivan", 5, "ivan@example.com");

        Assert.True(created.Id > 0);
        Assert.Equal("Ivan", created.Name);
        Assert.Equal(5, created.Grade);
        Assert.Equal("ivan@example.com", created.ContactInfo);
        Assert.Equal(1, await db.Pupils.CountAsync());
    }

    [Fact]
    public async Task GetByIdAsync_returns_null_for_missing_pupil()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new PupilRepository(db);

        var pupil = await repository.GetByIdAsync(999);

        Assert.Null(pupil);
    }
}

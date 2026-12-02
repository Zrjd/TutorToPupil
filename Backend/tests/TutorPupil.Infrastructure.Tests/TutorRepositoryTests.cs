using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Infrastructure.Tests;

public class TutorRepositoryTests
{
    [Fact]
    public async Task CreateAsync_persists_tutor_and_returns_dto()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new TutorRepository(db);

        var created = await repository.CreateAsync("Anna", "Math", 25m);

        Assert.True(created.Id > 0);
        Assert.Equal("Anna", created.Name);
        Assert.Equal("Math", created.Subject);
        Assert.Equal(25m, created.HourlyRate);
        Assert.Equal(1, await db.Tutors.CountAsync());
    }

    [Fact]
    public async Task GetAllAsync_returns_all_tutors()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new TutorRepository(db);
        await repository.CreateAsync("Anna", "Math", 25m);
        await repository.CreateAsync("Boris", "Physics", 30m);

        var tutors = await repository.GetAllAsync();

        Assert.Equal(2, tutors.Count);
    }

    [Fact]
    public async Task GetByIdAsync_returns_null_for_missing_tutor()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new TutorRepository(db);

        var tutor = await repository.GetByIdAsync(999);

        Assert.Null(tutor);
    }
}

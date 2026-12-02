using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Infrastructure.Tests;

public class LessonRepositoryTests
{
    [Fact]
    public async Task ScheduleAsync_persists_lesson_with_scheduled_status()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new LessonRepository(db);
        var scheduledAt = DateTime.UtcNow.AddDays(1);

        var created = await repository.ScheduleAsync(1, 2, scheduledAt, 60);

        Assert.True(created.Id > 0);
        Assert.Equal(1, created.TutorId);
        Assert.Equal(2, created.PupilId);
        Assert.Equal(60, created.DurationMinutes);
        Assert.Equal("Scheduled", created.Status);
        Assert.Equal(1, await db.Lessons.CountAsync());
    }

    [Fact]
    public async Task GetAllAsync_returns_scheduled_lessons()
    {
        await using var db = TestDbContextFactory.Create();
        var repository = new LessonRepository(db);
        await repository.ScheduleAsync(1, 2, DateTime.UtcNow.AddDays(1), 60);

        var lessons = await repository.GetAllAsync();

        var lesson = Assert.Single(lessons);
        Assert.Equal("Scheduled", lesson.Status);
    }
}

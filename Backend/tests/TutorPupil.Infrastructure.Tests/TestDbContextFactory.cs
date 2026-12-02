using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Infrastructure.Tests;

internal static class TestDbContextFactory
{
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"infrastructure-tests-{Guid.NewGuid()}")
            .Options;

        return new AppDbContext(options);
    }
}

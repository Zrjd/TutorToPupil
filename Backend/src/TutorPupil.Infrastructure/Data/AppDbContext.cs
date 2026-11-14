// src/TutorPupil.Infrastructure/Data/AppDbContext.cs
using Microsoft.EntityFrameworkCore;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<TutorEntity> Tutors => Set<TutorEntity>();
    public DbSet<PupilEntity> Pupils => Set<PupilEntity>();
    public DbSet<LessonEntity> Lessons => Set<LessonEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Настраиваем связи
        modelBuilder.Entity<LessonEntity>()
            .HasOne(l => l.Tutor)
            .WithMany()
            .HasForeignKey(l => l.TutorId);

        modelBuilder.Entity<LessonEntity>()
            .HasOne(l => l.Pupil)
            .WithMany()
            .HasForeignKey(l => l.PupilId);
    }
}
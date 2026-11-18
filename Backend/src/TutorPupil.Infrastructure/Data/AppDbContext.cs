// src/TutorPupil.Infrastructure/Data/AppDbContext.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

public class AppDbContext : IdentityDbContext<UserEntity, IdentityRole<int>, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<TutorEntity> Tutors => Set<TutorEntity>();
    public DbSet<PupilEntity> Pupils => Set<PupilEntity>();
    public DbSet<LessonEntity> Lessons => Set<LessonEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Обязательно для Identity!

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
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

    public DbSet<GroupEntity> Groups => Set<GroupEntity>();
    public DbSet<GroupMemberEntity> GroupMembers => Set<GroupMemberEntity>();
    public DbSet<MediaFileEntity> MediaFiles => Set<MediaFileEntity>();

    public DbSet<ExerciseEntity> Exercises => Set<ExerciseEntity>();
    public DbSet<DictionaryEntryEntity> DictionaryEntries => Set<DictionaryEntryEntity>();
    public DbSet<VocabularyItemEntity> VocabularyItems => Set<VocabularyItemEntity>();
    public DbSet<GapFillItemEntity> GapFillItems => Set<GapFillItemEntity>();
    public DbSet<GapFillBlankEntity> GapFillBlanks => Set<GapFillBlankEntity>();
    public DbSet<SentenceBuildItemEntity> SentenceBuildItems => Set<SentenceBuildItemEntity>();
    public DbSet<SentenceBuildWordEntity> SentenceBuildWords => Set<SentenceBuildWordEntity>();

    public DbSet<AssignmentEntity> Assignments => Set<AssignmentEntity>();
    public DbSet<SubmissionEntity> Submissions => Set<SubmissionEntity>();
    public DbSet<VocabularyAnswerEntity> VocabularyAnswers => Set<VocabularyAnswerEntity>();
    public DbSet<GapFillAnswerEntity> GapFillAnswers => Set<GapFillAnswerEntity>();
    public DbSet<SentenceBuildAnswerEntity> SentenceBuildAnswers => Set<SentenceBuildAnswerEntity>();

    public DbSet<ConversationEntity> Conversations => Set<ConversationEntity>();
    public DbSet<ConversationParticipantEntity> ConversationParticipants => Set<ConversationParticipantEntity>();
    public DbSet<MessageEntity> Messages => Set<MessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder); // Обязательно для Identity!

        ConfigureTutorPupilLessons(modelBuilder);
        ConfigureGroups(modelBuilder);
        ConfigureMedia(modelBuilder);
        ConfigureExercises(modelBuilder);
        ConfigureDictionary(modelBuilder);
        ConfigureAssignmentsAndSubmissions(modelBuilder);
        ConfigureChats(modelBuilder);
    }

    private static void ConfigureTutorPupilLessons(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TutorEntity>(e =>
        {
            e.HasOne(t => t.User)
                .WithOne()
                .HasForeignKey<TutorEntity>(t => t.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(t => t.UserId).IsUnique();
        });

        modelBuilder.Entity<PupilEntity>(e =>
        {
            e.HasOne(p => p.User)
                .WithOne()
                .HasForeignKey<PupilEntity>(p => p.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(p => p.UserId).IsUnique();
        });

        modelBuilder.Entity<LessonEntity>(e =>
        {
            e.Property(l => l.MeetingUrl).HasMaxLength(500);

            e.HasOne(l => l.Tutor)
                .WithMany()
                .HasForeignKey(l => l.TutorId);

            e.HasOne(l => l.Pupil)
                .WithMany()
                .HasForeignKey(l => l.PupilId);
        });
    }

    private static void ConfigureGroups(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GroupEntity>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(200).IsRequired();
            e.HasIndex(g => new { g.TutorId, g.IsArchived });

            e.HasOne(g => g.Tutor)
                .WithMany()
                .HasForeignKey(g => g.TutorId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GroupMemberEntity>(e =>
        {
            e.HasIndex(m => new { m.GroupId, m.PupilId }).IsUnique();

            e.HasOne(m => m.Group)
                .WithMany(g => g.Members)
                .HasForeignKey(m => m.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Pupil)
                .WithMany()
                .HasForeignKey(m => m.PupilId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureMedia(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MediaFileEntity>(e =>
        {
            e.Property(m => m.StorageKey).HasMaxLength(500).IsRequired();
            e.Property(m => m.ContentType).HasMaxLength(100).IsRequired();
            e.Property(m => m.OriginalFileName).HasMaxLength(260).IsRequired();
            e.HasIndex(m => new { m.TutorId, m.CreatedAt });

            e.HasOne(m => m.Tutor)
                .WithMany()
                .HasForeignKey(m => m.TutorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureExercises(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ExerciseEntity>(e =>
        {
            e.Property(x => x.Type).HasMaxLength(50).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.SourceLanguage).HasMaxLength(10);
            e.Property(x => x.TargetLanguage).HasMaxLength(10);
            e.HasIndex(x => new { x.TutorId, x.Type, x.IsArchived });

            e.HasOne(x => x.Tutor)
                .WithMany()
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VocabularyItemEntity>(e =>
        {
            e.Property(x => x.Word).HasMaxLength(200).IsRequired();
            e.Property(x => x.Translation).HasMaxLength(200).IsRequired();
            e.Property(x => x.ExternalImageUrl).HasMaxLength(500);
            e.HasIndex(x => new { x.ExerciseId, x.Order }).IsUnique();

            e.ToTable(t => t.HasCheckConstraint(
                "CK_VocabularyItems_ImageSource",
                "\"ImageMediaFileId\" IS NULL OR \"ExternalImageUrl\" IS NULL"));

            e.HasOne(x => x.Exercise)
                .WithMany(x => x.VocabularyItems)
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.ImageMediaFile)
                .WithMany()
                .HasForeignKey(x => x.ImageMediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<GapFillItemEntity>(e =>
        {
            e.Property(x => x.Text).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Distractors).HasColumnType("jsonb").IsRequired().HasDefaultValue("[]");
            e.HasIndex(x => new { x.ExerciseId, x.Order }).IsUnique();

            e.HasOne(x => x.Exercise)
                .WithMany(x => x.GapFillItems)
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GapFillBlankEntity>(e =>
        {
            e.Property(x => x.AcceptedAnswers).HasColumnType("jsonb").IsRequired();
            e.HasIndex(x => new { x.ItemId, x.Position }).IsUnique();

            e.HasOne(x => x.Item)
                .WithMany(x => x.Blanks)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SentenceBuildItemEntity>(e =>
        {
            e.Property(x => x.Translation).HasMaxLength(500).IsRequired();
            e.HasIndex(x => new { x.ExerciseId, x.Order }).IsUnique();

            e.HasOne(x => x.Exercise)
                .WithMany(x => x.SentenceBuildItems)
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SentenceBuildWordEntity>(e =>
        {
            e.Property(x => x.Word).HasMaxLength(100).IsRequired();
            e.HasIndex(x => new { x.ItemId, x.BankOrder }).IsUnique();
            e.HasIndex(x => new { x.ItemId, x.AnswerPosition })
                .IsUnique()
                .HasFilter("\"AnswerPosition\" IS NOT NULL");

            e.HasOne(x => x.Item)
                .WithMany(x => x.Words)
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }

    private static void ConfigureDictionary(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DictionaryEntryEntity>(e =>
        {
            e.Property(x => x.SourceLanguage).HasMaxLength(10).IsRequired();
            e.Property(x => x.TargetLanguage).HasMaxLength(10).IsRequired();
            e.Property(x => x.Word).HasMaxLength(200).IsRequired();
            e.Property(x => x.Translation).HasMaxLength(200).IsRequired();
            e.Property(x => x.ExternalImageUrl).HasMaxLength(500);
            e.HasIndex(x => new { x.TutorId, x.SourceLanguage, x.TargetLanguage, x.IsArchived });

            e.ToTable(t => t.HasCheckConstraint(
                "CK_DictionaryEntries_ImageSource",
                "\"ImageMediaFileId\" IS NULL OR \"ExternalImageUrl\" IS NULL"));

            e.HasOne(x => x.Tutor)
                .WithMany()
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.ImageMediaFile)
                .WithMany()
                .HasForeignKey(x => x.ImageMediaFileId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }

    private static void ConfigureAssignmentsAndSubmissions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AssignmentEntity>(e =>
        {
            e.HasIndex(x => new { x.GroupId, x.AssignedAt });
            e.HasIndex(x => new { x.PupilId, x.AssignedAt });
            e.HasIndex(x => x.ExerciseId);

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Assignments_Target",
                "(\"GroupId\" IS NOT NULL AND \"PupilId\" IS NULL) OR (\"GroupId\" IS NULL AND \"PupilId\" IS NOT NULL)"));

            e.HasOne(x => x.Exercise)
                .WithMany()
                .HasForeignKey(x => x.ExerciseId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Tutor)
                .WithMany()
                .HasForeignKey(x => x.TutorId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Group)
                .WithMany()
                .HasForeignKey(x => x.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Pupil)
                .WithMany()
                .HasForeignKey(x => x.PupilId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SubmissionEntity>(e =>
        {
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.HasIndex(x => new { x.AssignmentId, x.PupilId, x.AttemptNumber }).IsUnique();
            e.HasIndex(x => new { x.PupilId, x.Status, x.StartedAt });

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Submissions_Score",
                "\"Score\" >= 0 AND \"Score\" <= \"MaxScore\""));

            e.HasOne(x => x.Assignment)
                .WithMany(x => x.Submissions)
                .HasForeignKey(x => x.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Pupil)
                .WithMany()
                .HasForeignKey(x => x.PupilId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<VocabularyAnswerEntity>(e =>
        {
            e.Property(x => x.GivenText).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.SubmissionId, x.ItemId }).IsUnique();

            e.HasOne(x => x.Submission)
                .WithMany()
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Item)
                .WithMany()
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GapFillAnswerEntity>(e =>
        {
            e.Property(x => x.GivenText).HasMaxLength(200).IsRequired();
            e.HasIndex(x => new { x.SubmissionId, x.BlankId }).IsUnique();

            e.HasOne(x => x.Submission)
                .WithMany()
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Blank)
                .WithMany()
                .HasForeignKey(x => x.BlankId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SentenceBuildAnswerEntity>(e =>
        {
            e.Property(x => x.SelectedWordIds).HasColumnType("jsonb").IsRequired();
            e.HasIndex(x => new { x.SubmissionId, x.ItemId }).IsUnique();

            e.HasOne(x => x.Submission)
                .WithMany()
                .HasForeignKey(x => x.SubmissionId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Item)
                .WithMany()
                .HasForeignKey(x => x.ItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureChats(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ConversationEntity>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.GroupId)
                .IsUnique()
                .HasFilter("\"Kind\" = 'Group'");

            e.ToTable(t => t.HasCheckConstraint(
                "CK_Conversations_Kind",
                "(\"Kind\" = 'Group' AND \"GroupId\" IS NOT NULL) OR (\"Kind\" = 'Direct' AND \"GroupId\" IS NULL)"));

            e.HasOne(x => x.Group)
                .WithMany()
                .HasForeignKey(x => x.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.CreatedByUser)
                .WithMany()
                .HasForeignKey(x => x.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ConversationParticipantEntity>(e =>
        {
            e.HasKey(x => new { x.ConversationId, x.UserId });

            e.HasOne(x => x.Conversation)
                .WithMany(x => x.Participants)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MessageEntity>(e =>
        {
            e.Property(x => x.Body).HasMaxLength(4000).IsRequired();
            e.HasIndex(x => new { x.ConversationId, x.SentAt });

            e.HasOne(x => x.Conversation)
                .WithMany(x => x.Messages)
                .HasForeignKey(x => x.ConversationId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.SenderUser)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}

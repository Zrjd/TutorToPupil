using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Tests;

public class SchemaModelTests
{
    [Theory]
    [InlineData(typeof(GroupEntity))]
    [InlineData(typeof(GroupMemberEntity))]
    [InlineData(typeof(MediaFileEntity))]
    [InlineData(typeof(ExerciseEntity))]
    [InlineData(typeof(DictionaryEntryEntity))]
    [InlineData(typeof(VocabularyItemEntity))]
    [InlineData(typeof(GapFillItemEntity))]
    [InlineData(typeof(GapFillBlankEntity))]
    [InlineData(typeof(SentenceBuildItemEntity))]
    [InlineData(typeof(SentenceBuildWordEntity))]
    [InlineData(typeof(AssignmentEntity))]
    [InlineData(typeof(SubmissionEntity))]
    [InlineData(typeof(VocabularyAnswerEntity))]
    [InlineData(typeof(GapFillAnswerEntity))]
    [InlineData(typeof(SentenceBuildAnswerEntity))]
    [InlineData(typeof(ConversationEntity))]
    [InlineData(typeof(ConversationParticipantEntity))]
    [InlineData(typeof(MessageEntity))]
    public void Model_contains_entity(Type entityType)
    {
        using var db = TestDbContextFactory.Create();

        Assert.Contains(entityType, db.Model.GetEntityTypes().Select(t => t.ClrType));
    }

    [Fact]
    public void Submission_has_unique_attempt_index()
    {
        using var db = TestDbContextFactory.Create();
        var entity = db.Model.FindEntityType(typeof(SubmissionEntity))!;

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique &&
            index.Properties.Select(p => p.Name).SequenceEqual(
                new[] { nameof(SubmissionEntity.AssignmentId), nameof(SubmissionEntity.PupilId), nameof(SubmissionEntity.AttemptNumber) }));
    }

    [Fact]
    public void Conversation_participant_has_composite_key()
    {
        using var db = TestDbContextFactory.Create();
        var entity = db.Model.FindEntityType(typeof(ConversationParticipantEntity))!;

        Assert.Equal(
            new[] { nameof(ConversationParticipantEntity.ConversationId), nameof(ConversationParticipantEntity.UserId) },
            entity.FindPrimaryKey()!.Properties.Select(p => p.Name));
    }

    [Fact]
    public void Assignment_has_nullable_group_and_pupil_targets()
    {
        using var db = TestDbContextFactory.Create();
        var entity = db.Model.FindEntityType(typeof(AssignmentEntity))!;

        // The exclusivity rule itself is a check constraint in the PostgreSQL migration.
        Assert.True(entity.FindProperty(nameof(AssignmentEntity.GroupId))!.IsNullable);
        Assert.True(entity.FindProperty(nameof(AssignmentEntity.PupilId))!.IsNullable);
    }
}

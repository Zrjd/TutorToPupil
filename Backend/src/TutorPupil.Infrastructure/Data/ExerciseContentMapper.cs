using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Services;

namespace TutorPupil.Infrastructure.Data
{
    internal static class ExerciseContentMapper
    {
        internal static async Task<ExerciseDetailDto> MapDetailAsync(
            AppDbContext db, int exerciseId, ExerciseDto exercise)
        {
            List<VocabularyItemDto>? vocabularyItems = null;
            List<GapFillItemDto>? gapFillItems = null;
            List<GapFillBlankDto>? gapFillBlanks = null;
            List<SentenceBuildItemDto>? sentenceBuildItems = null;
            List<SentenceBuildWordDto>? sentenceBuildWords = null;

            switch (exercise.Type)
            {
                case ExerciseTypes.Vocabulary:
                    var vocabularyRows = await db.VocabularyItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new
                        {
                            i.Id,
                            i.ExerciseId,
                            i.Order,
                            i.Word,
                            Translations = i.Translations
                                .OrderBy(t => t.Ordinal)
                                .Select(t => t.Text)
                                .ToList(),
                            i.ImageMediaFileId,
                            i.ExternalImageUrl,
                            StorageKey = i.ImageMediaFile != null ? i.ImageMediaFile.StorageKey : null
                        })
                        .ToListAsync();
                    vocabularyItems = vocabularyRows
                        .Select(i => new VocabularyItemDto(
                            i.Id, i.ExerciseId, i.Order, i.Word, i.Translations,
                            i.ImageMediaFileId, i.ExternalImageUrl,
                            ResolveImageUrl(i.ExternalImageUrl, i.StorageKey)))
                        .ToList();
                    break;

                case ExerciseTypes.GapFill:
                    gapFillItems = await db.GapFillItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new GapFillItemDto(i.Id, i.ExerciseId, i.Order, i.Text, i.Distractors))
                        .ToListAsync();

                    gapFillBlanks = await db.GapFillBlanks
                        .AsNoTracking()
                        .Where(b => b.Item.ExerciseId == exerciseId)
                        .OrderBy(b => b.Item.Order)
                        .ThenBy(b => b.Position)
                        .Select(b => new GapFillBlankDto(b.Id, b.ItemId, b.Position, b.AcceptedAnswers))
                        .ToListAsync();
                    break;

                case ExerciseTypes.SentenceBuild:
                    var sentenceBuildItemRows = await db.SentenceBuildItems
                        .AsNoTracking()
                        .Where(i => i.ExerciseId == exerciseId)
                        .OrderBy(i => i.Order)
                        .Select(i => new { i.Id, i.ExerciseId, i.Order, i.Original, i.Translation })
                        .ToListAsync();

                    var sentenceBuildWordRows = await db.SentenceBuildWords
                        .AsNoTracking()
                        .Where(w => w.Item.ExerciseId == exerciseId)
                        .OrderBy(w => w.Item.Order)
                        .ThenBy(w => w.BankOrder)
                        .Select(w => new SentenceBuildWordDto(
                            w.Id, w.ItemId, w.Word, w.BankOrder, w.AnswerPosition))
                        .ToListAsync();

                    sentenceBuildItems = sentenceBuildItemRows
                        .Select(i => new SentenceBuildItemDto(
                            i.Id,
                            i.ExerciseId,
                            i.Order,
                            string.IsNullOrEmpty(i.Original)
                                ? string.Join(" ", sentenceBuildWordRows
                                    .Where(w => w.ItemId == i.Id && w.AnswerPosition.HasValue)
                                    .OrderBy(w => w.AnswerPosition))
                                : i.Original,
                            i.Translation))
                        .ToList();
                    sentenceBuildWords = sentenceBuildWordRows;
                    break;
            }

            return new ExerciseDetailDto(
                exercise,
                vocabularyItems,
                gapFillItems,
                gapFillBlanks,
                sentenceBuildItems,
                sentenceBuildWords);
        }

        internal static string? ResolveImageUrl(string? externalImageUrl, string? storageKey)
        {
            if (!string.IsNullOrWhiteSpace(externalImageUrl))
            {
                return externalImageUrl;
            }

            return string.IsNullOrWhiteSpace(storageKey)
                ? null
                : MediaFilePaths.PublicFile(storageKey);
        }
    }
}

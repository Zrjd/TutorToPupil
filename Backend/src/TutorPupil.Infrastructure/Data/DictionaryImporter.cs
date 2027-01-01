using System.Xml;
using System.Xml.Linq;
using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.Validators;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

/// <summary>Результат импорта одного направления словаря.</summary>
public sealed record DictionaryImportResult(int Added, int Updated, int Unchanged);

/// <summary>
/// Импортирует общие словарные записи из TEI-файлов FreeDict.
/// Повторный запуск обновляет существующие записи, а не создаёт дубли.
/// </summary>
public class DictionaryImporter
{
    private const string TeiNamespace = "http://www.tei-c.org/ns/1.0";
    private const int BatchSize = 500;

    private readonly AppDbContext _db;

    public DictionaryImporter(AppDbContext db) => _db = db;

    public async Task<DictionaryImportResult> ImportFileAsync(
        string filePath,
        string sourceLanguage,
        string targetLanguage,
        CancellationToken cancellationToken = default)
    {
        var source = sourceLanguage.Trim().ToLowerInvariant();
        var target = targetLanguage.Trim().ToLowerInvariant();

        var parsed = ReadEntries(filePath);
        var added = 0;
        var updated = 0;
        var unchanged = 0;

        foreach (var chunk in parsed.Chunk(BatchSize))
        {
            var words = chunk.Select(e => e.Word).ToList();
            var existing = await _db.DictionaryEntries
                .Include(e => e.Translations)
                .Where(e => e.TutorId == null
                    && e.SourceLanguage == source
                    && e.TargetLanguage == target
                    && words.Contains(e.Word))
                .ToListAsync(cancellationToken);

            var byWord = existing.ToDictionary(e => e.Word, StringComparer.Ordinal);

            foreach (var item in chunk)
            {
                if (byWord.TryGetValue(item.Word, out var entity))
                {
                    var current = entity.Translations
                        .OrderBy(t => t.Ordinal)
                        .Select(t => t.Text)
                        .ToList();
                    if (current.SequenceEqual(item.Translations, StringComparer.Ordinal))
                    {
                        unchanged++;
                        continue;
                    }

                    ReplaceTranslations(entity.Translations, item.Translations);
                    entity.UpdatedAt = DateTime.UtcNow;
                    updated++;
                }
                else
                {
                    var now = DateTime.UtcNow;
                    var created = new DictionaryEntryEntity
                    {
                        TutorId = null,
                        SourceLanguage = source,
                        TargetLanguage = target,
                        Word = item.Word,
                        CreatedAt = now,
                        UpdatedAt = now
                    };

                    var ordinal = 0;
                    foreach (var text in item.Translations)
                    {
                        created.Translations.Add(new DictionaryEntryTranslationEntity
                        {
                            Text = text,
                            Ordinal = ++ordinal
                        });
                    }

                    _db.DictionaryEntries.Add(created);
                    added++;
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        return new DictionaryImportResult(added, updated, unchanged);
    }

    private static List<ParsedEntry> ReadEntries(string filePath)
    {
        var byWord = new Dictionary<string, ParsedEntry>(StringComparer.Ordinal);

        var settings = new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Ignore,
            XmlResolver = null
        };

        using var stream = File.OpenRead(filePath);
        using var reader = XmlReader.Create(stream, settings);
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element
                || reader.LocalName != "entry"
                || reader.NamespaceURI != TeiNamespace)
            {
                continue;
            }

            XElement entry;
            using (var subtree = reader.ReadSubtree())
            {
                entry = XElement.Load(subtree);
            }

            var ns = XNamespace.Get(TeiNamespace);
            var word = entry.Element(ns + "form")?.Element(ns + "orth")?.Value.Trim();
            if (string.IsNullOrWhiteSpace(word) || word.Length > 200)
            {
                continue;
            }

            var translations = entry
                .Descendants(ns + "cit")
                .Where(c => (string?)c.Attribute("type") == "trans")
                .SelectMany(c => c.Elements(ns + "quote"))
                .Select(q => q.Value.Trim())
                .Where(t => t.Length > 0)
                .Select(t => t.Length > TranslationsRules.MaxLength
                    ? t[..TranslationsRules.MaxLength]
                    : t)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(TranslationsRules.MaxVariants)
                .ToList();

            if (translations.Count == 0)
            {
                continue;
            }

            if (byWord.TryGetValue(word, out var existing))
            {
                foreach (var translation in translations)
                {
                    if (existing.Translations.Count >= TranslationsRules.MaxVariants)
                    {
                        break;
                    }

                    if (!existing.Translations.Contains(translation, StringComparer.OrdinalIgnoreCase))
                    {
                        existing.Translations.Add(translation);
                    }
                }
            }
            else
            {
                byWord[word] = new ParsedEntry(word, translations);
            }
        }

        return byWord.Values.ToList();
    }

    private static void ReplaceTranslations(
        ICollection<DictionaryEntryTranslationEntity> target, IReadOnlyList<string> texts)
    {
        var existing = target.OrderBy(t => t.Ordinal).ToList();
        var replaceCount = Math.Min(existing.Count, texts.Count);

        for (var i = 0; i < replaceCount; i++)
        {
            existing[i].Text = texts[i];
            existing[i].Ordinal = i + 1;
        }

        for (var i = replaceCount; i < texts.Count; i++)
        {
            target.Add(new DictionaryEntryTranslationEntity
            {
                Text = texts[i],
                Ordinal = i + 1
            });
        }

        for (var i = replaceCount; i < existing.Count; i++)
        {
            target.Remove(existing[i]);
        }
    }

    private sealed record ParsedEntry(string Word, List<string> Translations);
}

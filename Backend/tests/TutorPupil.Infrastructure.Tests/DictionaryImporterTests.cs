using Microsoft.EntityFrameworkCore;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Infrastructure.Tests;

public class DictionaryImporterTests
{
    private const string SampleTei = """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE TEI SYSTEM "freedict-P5.dtd">
        <TEI xmlns="http://www.tei-c.org/ns/1.0">
          <entry>
            <form><orth>dog</orth></form>
            <sense>
              <cit type="trans" xml:lang="ru">
                <quote>пёс</quote>
                <quote>собака</quote>
              </cit>
            </sense>
          </entry>
          <entry>
            <form><orth>dog</orth></form>
            <sense>
              <cit type="trans" xml:lang="ru">
                <quote>собака</quote>
                <quote>собачка</quote>
              </cit>
            </sense>
          </entry>
          <entry>
            <form><orth>empty</orth></form>
            <sense><cit type="example"><quote>no translation</quote></cit></sense>
          </entry>
        </TEI>
        """;

    [Fact]
    public async Task ImportFileAsync_parses_variants_and_is_idempotent()
    {
        var path = Path.Combine(Path.GetTempPath(), $"freedict-{Guid.NewGuid():N}.tei");
        await File.WriteAllTextAsync(path, SampleTei);
        try
        {
            await using var db = TestDbContextFactory.Create();
            var importer = new DictionaryImporter(db);

            var first = await importer.ImportFileAsync(path, "en", "ru");
            var second = await importer.ImportFileAsync(path, "EN", "RU");

            Assert.Equal(1, first.Added);
            Assert.Equal(0, first.Updated);
            Assert.Equal(0, second.Added);
            Assert.Equal(1, second.Unchanged);

            var entry = await db.DictionaryEntries
                .Include(e => e.Translations)
                .SingleAsync();
            Assert.Null(entry.TutorId);
            Assert.Equal("en", entry.SourceLanguage);
            Assert.Equal("ru", entry.TargetLanguage);
            Assert.Equal("dog", entry.Word);
            Assert.Equal(
                new[] { "пёс", "собака", "собачка" },
                entry.Translations.OrderBy(t => t.Ordinal).Select(t => t.Text));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task ImportFileAsync_updates_changed_translations()
    {
        var path = Path.Combine(Path.GetTempPath(), $"freedict-{Guid.NewGuid():N}.tei");
        await File.WriteAllTextAsync(path, SampleTei);
        try
        {
            await using var db = TestDbContextFactory.Create();
            var importer = new DictionaryImporter(db);
            await importer.ImportFileAsync(path, "en", "ru");

            var changedTei = SampleTei.Replace("собачка", "псина");
            await File.WriteAllTextAsync(path, changedTei);
            var result = await importer.ImportFileAsync(path, "en", "ru");

            Assert.Equal(0, result.Added);
            Assert.Equal(1, result.Updated);
            var texts = await db.DictionaryEntryTranslations
                .OrderBy(t => t.Ordinal)
                .Select(t => t.Text)
                .ToListAsync();
            Assert.Equal(new[] { "пёс", "собака", "псина" }, texts);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TutorPupil.Infrastructure.Data;

namespace TutorPupil.Api.Cli;

/// <summary>Команда импорта готовых словарей FreeDict в общие записи.</summary>
public static class ImportDictionariesCli
{
    public const string CommandName = "import-dictionaries";

    public static bool IsImportCommand(string[] args) =>
        args.Length > 0 && string.Equals(args[0], CommandName, StringComparison.Ordinal);

    public static async Task<int> RunAsync(string[] args)
    {
        var inputs = new List<(string Source, string Target, string Path)>();
        string? engRus = null;
        string? rusEng = null;

        for (var i = 1; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg is "--help" or "-h")
            {
                PrintUsage();
                return 0;
            }

            if (arg == "--eng-rus" && i + 1 < args.Length)
            {
                engRus = args[++i];
            }
            else if (arg == "--rus-eng" && i + 1 < args.Length)
            {
                rusEng = args[++i];
            }
            else
            {
                Console.Error.WriteLine($"Неизвестный аргумент: {arg}");
                PrintUsage();
                return 2;
            }
        }

        if (engRus is not null)
        {
            inputs.Add(("en", "ru", engRus));
        }

        if (rusEng is not null)
        {
            inputs.Add(("ru", "en", rusEng));
        }

        if (inputs.Count == 0)
        {
            Console.Error.WriteLine("Не задан ни один файл словаря.");
            PrintUsage();
            return 2;
        }

        foreach (var (_, _, path) in inputs)
        {
            if (!File.Exists(path))
            {
                Console.Error.WriteLine($"Файл не найден: {path}");
                return 2;
            }
        }

        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.Error.WriteLine("Не задана строка подключения ConnectionStrings:DefaultConnection.");
            return 2;
        }

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        await using var db = new AppDbContext(options);
        var importer = new DictionaryImporter(db);

        foreach (var (source, target, path) in inputs)
        {
            Console.WriteLine($"Импорт {source}-{target}: {path}");
            var result = await importer.ImportFileAsync(path, source, target);
            Console.WriteLine(
                $"Готово {source}-{target}: добавлено {result.Added}, обновлено {result.Updated}, без изменений {result.Unchanged}.");
        }

        return 0;
    }

    private static void PrintUsage()
    {
        Console.WriteLine(
            $"Использование: dotnet run --project Backend/src/TutorPupil.Api -- {CommandName} " +
            "[--eng-rus <путь к eng-rus.tei>] [--rus-eng <путь к rus-eng.tei>]");
    }
}

using TutorPupil.Application.DTO;

namespace TutorPupil.Application.Services;

/// <summary>Фиксированный справочник уровней CEFR.</summary>
public static class CefrLevels
{
    public static readonly IReadOnlyList<LevelDto> All =
    [
        new("A1", "A1 — начальный"),
        new("A2", "A2 — элементарный"),
        new("B1", "B1 — средний"),
        new("B2", "B2 — выше среднего"),
        new("C1", "C1 — продвинутый"),
        new("C2", "C2 — свободный")
    ];

    private static readonly HashSet<string> Codes =
        All.Select(x => x.Code).ToHashSet(StringComparer.Ordinal);

    public static bool IsValid(string? code) =>
        !string.IsNullOrWhiteSpace(code) && Codes.Contains(code.Trim().ToUpperInvariant());

    public static string Normalize(string? code)
    {
        var value = code?.Trim().ToUpperInvariant();
        return IsValid(value) ? value! : string.Empty;
    }
}

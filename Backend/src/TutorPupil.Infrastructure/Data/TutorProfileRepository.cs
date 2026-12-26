using Microsoft.EntityFrameworkCore;
using TutorPupil.Application.DTO;
using TutorPupil.Application.Requests;
using TutorPupil.Application.Services;
using TutorPupil.Infrastructure.Entities;

namespace TutorPupil.Infrastructure.Data;

public class TutorProfileRepository : ITutorProfileService
{
    private readonly AppDbContext _db;

    public TutorProfileRepository(AppDbContext db) => _db = db;

    public async Task<ServiceResult<TutorProfileDto>> GetAsync(int userId)
    {
        var tutor = await _db.Tutors
            .AsNoTracking()
            .Include(t => t.Levels)
            .FirstOrDefaultAsync(t => t.UserId == userId);
        if (tutor is null)
        {
            return ServiceResult<TutorProfileDto>.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        return ServiceResult<TutorProfileDto>.Ok(MapProfile(tutor));
    }

    public async Task<ServiceResult<TutorProfileDto>> UpdateAsync(
        int userId, UpdateTutorProfileRequest request)
    {
        var tutor = await _db.Tutors
            .Include(t => t.Levels)
            .FirstOrDefaultAsync(t => t.UserId == userId);
        if (tutor is null)
        {
            return ServiceResult<TutorProfileDto>.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        var levels = NormalizeLevels(request.Levels);
        if (tutor.IsAvailable && levels.Count == 0)
        {
            return ServiceResult<TutorProfileDto>.Conflict(
                "Нельзя убрать все уровни, пока показ репетитора включён.");
        }

        tutor.Name = request.Name.Trim();
        tutor.Bio = request.Bio?.Trim() ?? string.Empty;
        SyncLevels(tutor, levels);
        await _db.SaveChangesAsync();

        return ServiceResult<TutorProfileDto>.Ok(MapProfile(tutor));
    }

    public async Task<ServiceResult<TutorProfileDto>> SetAvailabilityAsync(int userId, bool isAvailable)
    {
        var tutor = await _db.Tutors
            .Include(t => t.Levels)
            .FirstOrDefaultAsync(t => t.UserId == userId);
        if (tutor is null)
        {
            return ServiceResult<TutorProfileDto>.Forbidden("Учётная запись не привязана к преподавателю.");
        }

        if (isAvailable && tutor.Levels.Count == 0)
        {
            return ServiceResult<TutorProfileDto>.Conflict(
                "Выберите хотя бы один уровень перед включением показа.");
        }

        tutor.IsAvailable = isAvailable;
        await _db.SaveChangesAsync();
        return ServiceResult<TutorProfileDto>.Ok(MapProfile(tutor));
    }

    public async Task<ServiceResult<List<TutorCardDto>>> GetCatalogAsync()
    {
        var tutors = await _db.Tutors
            .AsNoTracking()
            .Include(t => t.Levels)
            .Where(t => t.IsAvailable && t.Levels.Any())
            .OrderBy(t => t.Name)
            .ThenBy(t => t.Id)
            .ToListAsync();

        return ServiceResult<List<TutorCardDto>>.Ok(tutors.Select(MapCard).ToList());
    }

    public async Task<ServiceResult<TutorCardDto>> GetCatalogItemAsync(int tutorId)
    {
        var tutor = await _db.Tutors
            .AsNoTracking()
            .Include(t => t.Levels)
            .FirstOrDefaultAsync(t => t.Id == tutorId && t.IsAvailable && t.Levels.Any());
        return tutor is null
            ? ServiceResult<TutorCardDto>.NotFound("Репетитор не найден или недоступен.")
            : ServiceResult<TutorCardDto>.Ok(MapCard(tutor));
    }

    private static List<string> NormalizeLevels(IEnumerable<string>? levels)
    {
        if (levels is null)
        {
            return [];
        }

        return levels
            .Select(CefrLevels.Normalize)
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(LevelOrder)
            .ToList();
    }

    private static void SyncLevels(TutorEntity tutor, List<string> levels)
    {
        var existing = tutor.Levels.Select(l => l.LevelCode).ToHashSet(StringComparer.Ordinal);
        foreach (var stale in tutor.Levels.Where(l => !levels.Contains(l.LevelCode)).ToList())
        {
            tutor.Levels.Remove(stale);
        }

        foreach (var level in levels.Where(l => !existing.Contains(l)))
        {
            tutor.Levels.Add(new TutorLevelEntity { TutorId = tutor.Id, LevelCode = level });
        }
    }

    private static TutorProfileDto MapProfile(TutorEntity tutor) =>
        new(tutor.Id, tutor.Name, tutor.Bio, OrderedLevels(tutor), tutor.IsAvailable);

    private static TutorCardDto MapCard(TutorEntity tutor) =>
        new(tutor.Id, tutor.Name, tutor.Bio, OrderedLevels(tutor));

    private static List<string> OrderedLevels(TutorEntity tutor) =>
        tutor.Levels.Select(l => l.LevelCode).OrderBy(LevelOrder).ToList();

    private static int LevelOrder(string code) =>
        CefrLevels.All.ToList().FindIndex(x => x.Code == code);
}

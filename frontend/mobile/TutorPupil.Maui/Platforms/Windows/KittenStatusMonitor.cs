using System.Diagnostics;
using Microsoft.Maui.Storage;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Maui.Services;

/// <summary>Держит состояние котёнка для иконки активного окна Windows.</summary>
internal static class KittenStatusMonitor
{
    private const string CacheKey = "kitten_icon.cached_mood";
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static volatile bool _isPupil;
    private static AssignmentKittenMood? _cachedMood;
    private static DateTime _lastFetchUtc = DateTime.MinValue;

    public static void SyncSession(bool signedIn, string? role)
    {
        _isPupil = signedIn && string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase);
        if (!_isPupil)
        {
            _cachedMood = null;
            Preferences.Default.Remove(CacheKey);
            KittenWindowIconManager.Apply(AssignmentKittenMood.Happy);
            return;
        }

        var saved = Preferences.Default.Get(CacheKey, string.Empty);
        if (Enum.TryParse<AssignmentKittenMood>(saved, out var cached))
        {
            _cachedMood = cached;
            KittenWindowIconManager.Apply(cached);
        }
        else
        {
            _cachedMood = null;
            KittenWindowIconManager.Apply(AssignmentKittenMood.Sleeping);
        }

        _ = RefreshAsync(force: true);
    }

    public static async Task RefreshAsync(bool force = false)
    {
        if (!_isPupil)
        {
            KittenWindowIconManager.Apply(AssignmentKittenMood.Happy);
            return;
        }

        if (!force && DateTime.UtcNow - _lastFetchUtc < TimeSpan.FromSeconds(20))
        {
            return;
        }

        if (!await Gate.WaitAsync(0))
        {
            return;
        }

        try
        {
            if (!_isPupil)
            {
                KittenWindowIconManager.Apply(AssignmentKittenMood.Happy);
                return;
            }

            _lastFetchUtc = DateTime.UtcNow;
            var exercise = MauiProgram.Services.GetRequiredService<IPupilExerciseService>();
            var result = await exercise.GetAssignmentsAsync();
            if (!_isPupil)
            {
                return;
            }

            if (result.IsSuccess && result.Value is not null)
            {
                ApplyState(
                    PupilAssignmentProgress.GetWidgetState(
                        isSignedIn: true,
                        isPupil: true,
                        assignments: result.Value,
                        previousMood: _cachedMood),
                    cache: true);
            }
            else
            {
                // Network/API failure keeps the last cached mood, or stays asleep without cache.
                KittenWindowIconManager.Apply(_cachedMood ?? AssignmentKittenMood.Sleeping);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten status refresh failed: {ex.Message}");
            KittenWindowIconManager.Apply(_cachedMood ?? AssignmentKittenMood.Sleeping);
        }
        finally
        {
            Gate.Release();
        }
    }

    public static void ReportAssignments(IReadOnlyList<PupilAssignmentListItemDto> assignments)
    {
        if (!_isPupil)
        {
            return;
        }

        _lastFetchUtc = DateTime.UtcNow;
        ApplyState(PupilAssignmentProgress.GetState(assignments), cache: true);
    }

    private static void ApplyState(AssignmentKittenState state, bool cache)
    {
        _cachedMood = state.Mood;
        if (cache)
        {
            Preferences.Default.Set(CacheKey, state.Mood.ToString());
        }

        KittenWindowIconManager.Apply(state.Mood);
    }
}

using System.Diagnostics;
using System.Text.Json;
using Microsoft.JSInterop;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;

namespace TutorPupil.Web.Client.Services;

/// <summary>
/// Общий источник состояния котёнка для favicon и карточки «Мои учителя».
/// Favicon повторяет правило виджета: при ошибке сохраняет последнее состояние,
/// а без кэша спит.
/// </summary>
public sealed class KittenStatusService
{
    private const string TokenKey = "tutorpupil_jwt_token";
    private const string MoodStorageKey = "tutorpupil_kitten_mood";
    private static readonly TimeSpan ReuseOutcomeWindow = TimeSpan.FromSeconds(2);

    private readonly AuthService _auth;
    private readonly IPupilExerciseService _exercise;
    private readonly CurrentUserState _currentUser;
    private readonly IJSRuntime _js;

    private AssignmentKittenState _state = PupilAssignmentProgress.GetState(null);
    private bool _hasPupilState;
    private AssignmentKittenMood? _cachedMood;
    private Task<FetchOutcome>? _pending;
    private FetchOutcome? _lastOutcome;
    private DateTimeOffset _lastOutcomeAt;

    public KittenStatusService(
        AuthService auth,
        IPupilExerciseService exercise,
        CurrentUserState currentUser,
        IJSRuntime js)
    {
        _auth = auth;
        _exercise = exercise;
        _currentUser = currentUser;
        _js = js;
    }

    public AssignmentKittenState State => _state;

    public Task RefreshIconAsync(bool force = true) => RefreshCoreAsync(force);

    /// <summary>Возвращает список для карточки; null означает ошибку загрузки.</summary>
    public async Task<IReadOnlyList<PupilAssignmentListItemDto>?> RefreshAssignmentsAsync(bool force = false)
    {
        var outcome = await RefreshCoreAsync(force);
        return outcome.Success ? outcome.Assignments : null;
    }

    private Task<FetchOutcome> RefreshCoreAsync(bool force)
    {
        if (_pending is not null)
        {
            return _pending;
        }

        if (!force && _lastOutcome is { Success: true } &&
            DateTimeOffset.UtcNow - _lastOutcomeAt < ReuseOutcomeWindow)
        {
            return Task.FromResult(_lastOutcome);
        }

        var tcs = new TaskCompletionSource<FetchOutcome>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = tcs.Task;
        _ = CompleteRefreshAsync(tcs);
        return tcs.Task;
    }

    private async Task CompleteRefreshAsync(TaskCompletionSource<FetchOutcome> tcs)
    {
        FetchOutcome outcome;
        try
        {
            outcome = await ExecuteRefreshAsync();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten status refresh failed: {ex.Message}");
            outcome = FetchOutcome.Failed;
        }

        _lastOutcome = outcome;
        _lastOutcomeAt = DateTimeOffset.UtcNow;
        _pending = null;
        tcs.TrySetResult(outcome);
    }

    private async Task<FetchOutcome> ExecuteRefreshAsync()
    {
        if (!_auth.HasToken)
        {
            await ApplyLoggedOutAsync();
            return FetchOutcome.Failed;
        }

        var role = await ReadTokenRoleAsync();
        if (role is not null && !string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase))
        {
            await ApplyLoggedOutAsync();
            return FetchOutcome.Failed;
        }

        var previousMood = await GetPreviousMoodAsync();
        if (previousMood.HasValue)
        {
            if (!_hasPupilState || _state.Mood != previousMood.Value)
            {
                _state = new AssignmentKittenState(
                    previousMood.Value,
                    null,
                    string.Empty,
                    string.Empty,
                    string.Empty);
                await ApplyMoodAsync(previousMood.Value);
            }

            _hasPupilState = true;
            _cachedMood = previousMood;
        }
        else
        {
            _state = PupilAssignmentProgress.GetState(null);
            _hasPupilState = true;
            await ApplyMoodAsync(AssignmentKittenMood.Sleeping);
        }

        if (role is null)
        {
            var user = await _currentUser.GetAsync();
            role = user?.Role;
        }

        if (!string.Equals(role, "Pupil", StringComparison.OrdinalIgnoreCase))
        {
            await ApplyLoggedOutAsync();
            return FetchOutcome.Failed;
        }

        try
        {
            var result = await _exercise.GetAssignmentsAsync();
            if (result.IsSuccess && result.Value is not null)
            {
                _state = PupilAssignmentProgress.GetState(result.Value);
                _cachedMood = _state.Mood;
                await SaveMoodAsync(_state.Mood);
                await ApplyMoodAsync(_state.Mood);
                return new FetchOutcome(true, result.Value);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten assignments load failed: {ex.Message}");
        }

        return new FetchOutcome(false, null);
    }

    private async Task<AssignmentKittenMood?> GetPreviousMoodAsync()
    {
        if (_hasPupilState)
        {
            return _state.Mood;
        }

        if (_cachedMood.HasValue)
        {
            return _cachedMood;
        }

        try
        {
            var saved = await _js.InvokeAsync<string?>("sessionStorage.getItem", MoodStorageKey);
            if (Enum.TryParse<AssignmentKittenMood>(saved, ignoreCase: true, out var mood))
            {
                _cachedMood = mood;
                return mood;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten mood read failed: {ex.Message}");
        }

        return null;
    }

    private async Task ApplyLoggedOutAsync()
    {
        _hasPupilState = false;
        _cachedMood = null;
        _state = PupilAssignmentProgress.GetState(Array.Empty<PupilAssignmentListItemDto>());
        await RemoveMoodAsync();
        await ApplyMoodAsync(AssignmentKittenMood.Happy);
    }

    private async Task SaveMoodAsync(AssignmentKittenMood mood)
    {
        try
        {
            await _js.InvokeVoidAsync("sessionStorage.setItem", MoodStorageKey, mood.ToString());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten mood save failed: {ex.Message}");
        }
    }

    private async Task RemoveMoodAsync()
    {
        try
        {
            await _js.InvokeVoidAsync("sessionStorage.removeItem", MoodStorageKey);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten mood clear failed: {ex.Message}");
        }
    }

    private async Task ApplyMoodAsync(AssignmentKittenMood mood)
    {
        try
        {
            await _js.InvokeVoidAsync("kittenAppIcon.applyMood", mood.ToString().ToLowerInvariant());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten favicon update failed: {ex.Message}");
        }
    }

    private async Task<string?> ReadTokenRoleAsync()
    {
        try
        {
            var token = await _js.InvokeAsync<string?>("localStorage.getItem", TokenKey);
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var parts = token.Split('.');
            if (parts.Length < 2)
            {
                return null;
            }

            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = (payload.Length % 4) switch
            {
                2 => payload + "==",
                3 => payload + "=",
                _ => payload
            };

            using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
            foreach (var name in new[]
                     {
                         "role",
                         "http://schemas.microsoft.com/ws/2008/06/identity/claims/role"
                     })
            {
                if (document.RootElement.TryGetProperty(name, out var value) &&
                    value.ValueKind == JsonValueKind.String)
                {
                    return value.GetString();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Kitten token role read failed: {ex.Message}");
        }

        return null;
    }

    private sealed record FetchOutcome(bool Success, IReadOnlyList<PupilAssignmentListItemDto>? Assignments)
    {
        public static FetchOutcome Failed { get; } = new(false, null);
    }
}

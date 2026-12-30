using Android.Content;
using Android.Util;
using AndroidX.Work;
using Microsoft.Maui.Storage;
using TutorPupil.Client.Contracts.DTO;
using TutorPupil.Client.Services;
using TutorPupil.Maui.Services;

namespace TutorPupil.Maui.Widgets;

/// <summary>Загружает задания ученика в фоне и обновляет виджет котёнка.</summary>
public sealed class KittenWidgetWorker : Worker
{
    private const string TokenKey = "tutorpupil_jwt_token";
    private const string LogTag = nameof(KittenWidgetWorker);

    private readonly Context _context;

    public KittenWidgetWorker(Context context, WorkerParameters workerParameters)
        : base(context, workerParameters)
    {
        _context = context;
    }

    public override ListenableWorker.Result DoWork()
    {
        try
        {
            UpdateAsync(_context, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Log.Debug(LogTag, ex.Message);
        }

        return ListenableWorker.Result.InvokeSuccess();
    }

    private static async Task UpdateAsync(Context context, CancellationToken ct)
    {
        var (tokenOk, token) = await ReadTokenAsync();
        bool isSignedIn;
        bool isPupil;
        if (tokenOk)
        {
            isSignedIn = !string.IsNullOrWhiteSpace(token);
            isPupil = isSignedIn
                && string.Equals(JwtClaims.ReadRole(token), "Pupil", StringComparison.OrdinalIgnoreCase);
            KittenWidgetStateStore.SaveAuth(isSignedIn, isPupil);
        }
        else
        {
            var auth = KittenWidgetStateStore.ReadAuth();
            isSignedIn = !string.Equals(auth, KittenWidgetStateStore.AuthSignedOut, StringComparison.Ordinal);
            isPupil = string.Equals(auth, KittenWidgetStateStore.AuthPupil, StringComparison.Ordinal);
        }

        var expectedAuth = KittenWidgetStateStore.AuthValue(isSignedIn, isPupil);

        List<PupilAssignmentListItemDto>? assignments = null;
        if (isSignedIn && isPupil)
        {
            try
            {
                var baseUrl = Operators.GetApiBaseUrl();
                using var http = new HttpClient
                {
                    BaseAddress = new Uri(baseUrl),
                    Timeout = TimeSpan.FromSeconds(15)
                };
                var service = new PupilExerciseService(http, baseUrl);
                service.UseToken(token);
                var result = await service.GetAssignmentsAsync(ct);
                if (result.IsSuccess && result.Value is not null)
                {
                    assignments = result.Value;
                }
            }
            catch (Exception ex)
            {
                Log.Debug(LogTag, ex.Message);
            }
        }

        if (!string.Equals(KittenWidgetStateStore.ReadAuth(), expectedAuth, StringComparison.Ordinal))
        {
            return;
        }

        var previous = KittenWidgetStateStore.ReadCached();
        if (!isSignedIn || !isPupil)
        {
            KittenWidgetStateStore.ClearCache();
        }
        else if (assignments is not null)
        {
            KittenWidgetStateStore.SaveCached(PupilAssignmentProgress.GetState(assignments));
        }

        var state = PupilAssignmentProgress.GetWidgetState(
            isSignedIn,
            isPupil,
            assignments,
            previous.Mood,
            previous.Badge);

        var shouldAnimate = isSignedIn
            && isPupil
            && KittenWidgetSettings.AnimateOnRefresh
            && previous.Mood.HasValue
            && (previous.Mood.Value != state.Mood
                || !string.Equals(previous.Badge, state.Badge, StringComparison.Ordinal));

        KittenWidgetRenderer.UpdateAllWidgets(context, state, shouldAnimate);
    }

    private static async Task<(bool Ok, string? Token)> ReadTokenAsync()
    {
        try
        {
            return (true, await SecureStorage.Default.GetAsync(TokenKey));
        }
        catch (Exception ex)
        {
            Log.Debug(LogTag, ex.Message);
            return (false, null);
        }
    }
}

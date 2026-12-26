using System.Collections.Concurrent;

namespace TutorPupil.Infrastructure.Data;

/// <summary>Минимальный интервал между письмами на один email.</summary>
public sealed class PasswordResetThrottle
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(60);
    private readonly ConcurrentDictionary<string, DateTime> _last = new(StringComparer.OrdinalIgnoreCase);

    public bool TryAcquire(string email, DateTime now)
    {
        if (_last.Count > 10_000)
        {
            foreach (var pair in _last.Where(p => now - p.Value > Interval).ToList())
            {
                _last.TryRemove(pair.Key, out _);
            }
        }

        var accepted = false;
        _last.AddOrUpdate(
            email,
            _ => { accepted = true; return now; },
            (_, previous) =>
            {
                if (now - previous < Interval)
                {
                    return previous;
                }

                accepted = true;
                return now;
            });
        return accepted;
    }
}

namespace Shelfie.API;

/// <summary>
/// A <see cref="TimeProvider"/> whose "now" can be moved forward or back by a whole number of days,
/// so demos can show time-based rules without waiting.
/// </summary>
public sealed class DemoTimeProvider : TimeProvider
{
    private int _offsetDays;

    public int OffsetDays => Volatile.Read(ref _offsetDays);

    public bool IsSimulated => OffsetDays != 0;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow().AddDays(OffsetDays);

    public void Advance(int days) => Interlocked.Add(ref _offsetDays, days);

    /// <summary>Makes today equal <paramref name="date"/> (in local time).</summary>
    public void SetToday(DateOnly date)
    {
        var realToday = DateOnly.FromDateTime(base.GetLocalNow().DateTime);
        Volatile.Write(ref _offsetDays, date.DayNumber - realToday.DayNumber);
    }

    public void Reset() => Volatile.Write(ref _offsetDays, 0);
}

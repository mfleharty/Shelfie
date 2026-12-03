namespace Shelfie.Managers;

/// <summary>Helpers for inclusive ranges of whole days.</summary>
public static class DateRange
{
    /// <summary>True if the two inclusive ranges share at least one day. Adjacent ranges do not overlap.</summary>
    public static bool Overlaps(DateOnly startA, DateOnly endA, DateOnly startB, DateOnly endB)
        => startA <= endB && startB <= endA;

    /// <summary>True if the inner inclusive range lies entirely inside the outer one.</summary>
    public static bool Contains(DateOnly outerStart, DateOnly outerEnd, DateOnly innerStart, DateOnly innerEnd)
        => outerStart <= innerStart && innerEnd <= outerEnd;
}

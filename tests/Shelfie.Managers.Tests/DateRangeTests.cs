namespace Shelfie.Managers.Tests;

public class DateRangeTests
{
    private static DateOnly D(int day) => new(2026, 12, day);

    [Fact]
    public void Ranges_sharing_a_day_overlap()
        => Assert.True(DateRange.Overlaps(D(1), D(5), D(5), D(9)));

    [Fact]
    public void Adjacent_ranges_do_not_overlap()
        => Assert.False(DateRange.Overlaps(D(1), D(4), D(5), D(9)));

    [Fact]
    public void A_range_inside_another_overlaps_it()
        => Assert.True(DateRange.Overlaps(D(1), D(10), D(3), D(4)));

    [Fact]
    public void Disjoint_ranges_do_not_overlap()
        => Assert.False(DateRange.Overlaps(D(1), D(2), D(8), D(9)));

    [Fact]
    public void Contains_is_inclusive_at_both_ends()
        => Assert.True(DateRange.Contains(D(1), D(10), D(1), D(10)));

    [Fact]
    public void Contains_is_false_when_the_inner_range_sticks_out()
        => Assert.False(DateRange.Contains(D(1), D(10), D(9), D(11)));
}

using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class RadiusTests
{
    [Fact]
    public void Distance_to_self_is_zero()
        => Assert.Equal(0, Radius.DistanceMiles(FakeGeocoder.Lincoln, FakeGeocoder.Lincoln), 6);

    [Fact]
    public void Distance_is_symmetric()
        => Assert.Equal(
            Radius.DistanceMiles(FakeGeocoder.Lincoln, FakeGeocoder.Omaha),
            Radius.DistanceMiles(FakeGeocoder.Omaha, FakeGeocoder.Lincoln),
            6);

    [Fact]
    public void Lincoln_to_Omaha_is_about_52_miles()
        => Assert.InRange(Radius.DistanceMiles(FakeGeocoder.Lincoln, FakeGeocoder.Omaha), 51, 53);

    [Fact]
    public void Waverly_is_within_the_Radius_of_Lincoln()
        => Assert.True(Radius.IsWithin(FakeGeocoder.Lincoln, FakeGeocoder.Waverly));

    [Fact]
    public void Omaha_is_outside_the_Radius_of_Lincoln()
        => Assert.False(Radius.IsWithin(FakeGeocoder.Lincoln, FakeGeocoder.Omaha));

    [Fact]
    public void Radius_is_fifty_miles()
        => Assert.Equal(50, Radius.Miles);
}

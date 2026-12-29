using Microsoft.Extensions.DependencyInjection;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Tests;

public class UserAccessorTests : AccessorTestBase
{
    private IUserAccessor Users => Services.GetRequiredService<IUserAccessor>();

    private static User NewUser(string name) =>
        new(Guid.NewGuid(), name, $"{name}@example.com", "12 O St, Lincoln NE 68502", new GeoLocation(40.7894, -96.7086));

    [Fact]
    public async Task A_saved_User_round_trips_including_its_location()
    {
        var user = NewUser("Olive");
        await Users.SaveAsync(user);
        Assert.Equal(user, await Users.GetAsync(user.Id));
    }

    [Fact]
    public async Task An_unknown_User_is_null()
        => Assert.Null(await Users.GetAsync(Guid.NewGuid()));

    [Fact]
    public async Task Saving_again_updates_rather_than_duplicates()
    {
        var user = NewUser("Olive");
        await Users.SaveAsync(user);
        var moved = user with { ResidenceAddress = "Omaha NE 68102", ResidenceLocation = new GeoLocation(41.2565, -95.9345) };
        await Users.SaveAsync(moved);

        Assert.Equal(moved, await Users.GetAsync(user.Id));
        Assert.Single(await Users.ListAsync());
    }

    [Fact]
    public async Task Users_are_listed_by_name()
    {
        await Users.SaveAsync(NewUser("Cara"));
        await Users.SaveAsync(NewUser("Ben"));
        await Users.SaveAsync(NewUser("Aaron"));
        Assert.Equal(["Aaron", "Ben", "Cara"], (await Users.ListAsync()).Select(u => u.Name).ToList());
    }
}

public class ToolAccessorTests : AccessorTestBase
{
    private IToolAccessor Tools => Services.GetRequiredService<IToolAccessor>();

    [Fact]
    public async Task A_saved_Tool_round_trips_including_its_Category()
    {
        var tool = new Tool(Guid.NewGuid(), Guid.NewGuid(), "Mixer", "5-quart", Category.Kitchen, "http://example.com/p.png");
        await Tools.SaveAsync(tool);
        Assert.Equal(tool, await Tools.GetAsync(tool.Id));
    }

    [Fact]
    public async Task Tools_can_be_listed_by_Owner()
    {
        var olive = Guid.NewGuid();
        var ben = Guid.NewGuid();
        await Tools.SaveAsync(new Tool(Guid.NewGuid(), olive, "Drill", "", Category.PowerTools, null));
        await Tools.SaveAsync(new Tool(Guid.NewGuid(), olive, "Trimmer", "", Category.Garden, null));
        await Tools.SaveAsync(new Tool(Guid.NewGuid(), ben, "Saw", "", Category.PowerTools, null));

        Assert.Equal(["Drill", "Trimmer"], (await Tools.ListByOwnerAsync(olive)).Select(t => t.Name).ToList());
        Assert.Equal(3, (await Tools.ListAsync()).Count);
    }

    [Fact]
    public async Task A_removed_Tool_is_no_longer_found_or_listed()
    {
        var olive = Guid.NewGuid();
        var drill = new Tool(Guid.NewGuid(), olive, "Drill", "", Category.PowerTools, null);
        var trimmer = new Tool(Guid.NewGuid(), olive, "Trimmer", "", Category.Garden, null);
        await Tools.SaveAsync(drill);
        await Tools.SaveAsync(trimmer);

        await Tools.RemoveAsync(drill.Id);
        await Tools.RemoveAsync(drill.Id);

        Assert.Null(await Tools.GetAsync(drill.Id));
        Assert.Equal([trimmer], await Tools.ListByOwnerAsync(olive));
        Assert.Equal([trimmer], await Tools.ListAsync());
    }

    [Fact]
    public async Task Saving_a_removed_Tool_does_not_bring_it_back()
    {
        var drill = new Tool(Guid.NewGuid(), Guid.NewGuid(), "Drill", "", Category.PowerTools, null);
        await Tools.SaveAsync(drill);
        await Tools.RemoveAsync(drill.Id);

        await Tools.SaveAsync(drill with { Name = "Hammer drill" });

        Assert.Null(await Tools.GetAsync(drill.Id));
    }
}

public class AvailabilityWindowAccessorTests : AccessorTestBase
{
    private IAvailabilityWindowAccessor Windows => Services.GetRequiredService<IAvailabilityWindowAccessor>();

    [Fact]
    public async Task A_Window_round_trips_with_whole_day_dates()
    {
        var w = new AvailabilityWindow(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 24));
        await Windows.SaveAsync(w);
        Assert.Equal(w, await Windows.GetAsync(w.Id));
    }

    [Fact]
    public async Task Windows_for_a_Tool_are_listed_in_date_order()
    {
        var tool = Guid.NewGuid();
        var later = new AvailabilityWindow(Guid.NewGuid(), tool, new DateOnly(2026, 12, 20), new DateOnly(2026, 12, 25));
        var earlier = new AvailabilityWindow(Guid.NewGuid(), tool, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5));
        var other = new AvailabilityWindow(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 5));
        await Windows.SaveAsync(later);
        await Windows.SaveAsync(earlier);
        await Windows.SaveAsync(other);

        Assert.Equal([earlier, later], await Windows.ListByToolAsync(tool));
    }

    [Fact]
    public async Task A_deleted_Window_is_gone_and_deleting_twice_is_harmless()
    {
        var w = new AvailabilityWindow(Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 4), new DateOnly(2026, 12, 6));
        await Windows.SaveAsync(w);
        await Windows.DeleteAsync(w.Id);
        await Windows.DeleteAsync(w.Id);
        Assert.Null(await Windows.GetAsync(w.Id));
    }
}

public class ReservationAccessorTests : AccessorTestBase
{
    private IReservationAccessor Reservations => Services.GetRequiredService<IReservationAccessor>();

    [Fact]
    public async Task A_Reservation_round_trips_including_its_status()
    {
        var r = new Reservation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 8), ReservationStatus.Pending);
        await Reservations.SaveAsync(r);
        Assert.Equal(r, await Reservations.GetAsync(r.Id));
    }

    [Fact]
    public async Task Changing_the_status_updates_the_stored_Reservation()
    {
        var r = new Reservation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 8), ReservationStatus.Pending);
        await Reservations.SaveAsync(r);
        await Reservations.SaveAsync(r with { Status = ReservationStatus.Accepted });

        Assert.Equal(ReservationStatus.Accepted, (await Reservations.GetAsync(r.Id))!.Status);
        Assert.Single(await Reservations.ListByToolAsync(r.ToolId));
    }

    [Fact]
    public async Task Reservations_can_be_listed_by_Tool_and_by_Borrower()
    {
        var tool = Guid.NewGuid();
        var ben = Guid.NewGuid();
        var cara = Guid.NewGuid();
        await Reservations.SaveAsync(new Reservation(Guid.NewGuid(), tool, ben, new DateOnly(2026, 12, 6), new DateOnly(2026, 12, 7), ReservationStatus.Pending));
        await Reservations.SaveAsync(new Reservation(Guid.NewGuid(), tool, cara, new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 10), ReservationStatus.Pending));
        await Reservations.SaveAsync(new Reservation(Guid.NewGuid(), Guid.NewGuid(), ben, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), ReservationStatus.Pending));

        Assert.Equal(2, (await Reservations.ListByToolAsync(tool)).Count);
        Assert.Equal(2, (await Reservations.ListByBorrowerAsync(ben)).Count);
        Assert.Single(await Reservations.ListByBorrowerAsync(cara));
    }

    [Fact]
    public async Task Saving_many_Reservations_together_updates_existing_ones_and_adds_new_ones()
    {
        var tool = Guid.NewGuid();
        var accepted = new Reservation(Guid.NewGuid(), tool, Guid.NewGuid(), new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 6), ReservationStatus.Pending);
        var competing = new Reservation(Guid.NewGuid(), tool, Guid.NewGuid(), new DateOnly(2026, 12, 5), new DateOnly(2026, 12, 8), ReservationStatus.Pending);
        await Reservations.SaveAsync(accepted);
        await Reservations.SaveAsync(competing);
        var added = new Reservation(Guid.NewGuid(), tool, Guid.NewGuid(), new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 14), ReservationStatus.Pending);

        await Reservations.SaveManyAsync([
            accepted with { Status = ReservationStatus.Accepted },
            competing with { Status = ReservationStatus.Declined },
            added]);

        Assert.Equal(ReservationStatus.Accepted, (await Reservations.GetAsync(accepted.Id))!.Status);
        Assert.Equal(ReservationStatus.Declined, (await Reservations.GetAsync(competing.Id))!.Status);
        Assert.Equal(added, await Reservations.GetAsync(added.Id));
        Assert.Equal(3, (await Reservations.ListByToolAsync(tool)).Count);
    }
}

public class StubGeocoderTests : AccessorTestBase
{
    private IGeocoder Geocoder => Services.GetRequiredService<IGeocoder>();

    [Fact]
    public async Task A_known_postal_code_resolves()
    {
        var location = await Geocoder.GeocodeAsync("12 O St, Lincoln NE 68502");
        Assert.NotNull(location);
        Assert.InRange(location!.Latitude, 40.7, 40.9);
    }

    [Fact]
    public async Task An_unknown_postal_code_does_not_resolve()
        => Assert.Null(await Geocoder.GeocodeAsync("Somewhere NE 99999"));

    [Fact]
    public async Task An_address_without_a_postal_code_does_not_resolve()
        => Assert.Null(await Geocoder.GeocodeAsync("Atlantis"));

    [Fact]
    public async Task Omaha_and_Lincoln_resolve_to_different_places()
    {
        var lincoln = await Geocoder.GeocodeAsync("Lincoln NE 68502");
        var omaha = await Geocoder.GeocodeAsync("Omaha NE 68102");
        Assert.NotEqual(lincoln, omaha);
    }
}

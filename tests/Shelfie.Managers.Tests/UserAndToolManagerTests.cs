using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class UserManagerTests
{
    [Fact]
    public async Task Register_creates_a_User_with_a_resolved_Residence()
    {
        var w = new World();
        var user = await w.AddUserAsync("Olive");
        Assert.Equal(FakeGeocoder.Lincoln, user.ResidenceLocation);
        Assert.Single(await w.Users.ListAsync());
    }

    [Fact]
    public async Task Register_rejects_an_address_that_does_not_resolve()
        => await Assert.ThrowsAsync<RuleViolationException>(() => new World().AddUserAsync("Nobody", "Atlantis"));

    [Fact]
    public async Task Register_requires_a_name()
        => await Assert.ThrowsAsync<RuleViolationException>(() => new World().Users.RegisterAsync(" ", "x@example.com", "Lincoln"));

    [Fact]
    public async Task ChangeResidence_updates_the_location()
    {
        var w = new World();
        var user = await w.AddUserAsync("Olive");
        var moved = await w.Users.ChangeResidenceAsync(user.Id, "Omaha");
        Assert.Equal(FakeGeocoder.Omaha, moved.ResidenceLocation);
    }

    [Fact]
    public async Task ChangeResidence_rejects_an_unresolvable_address_and_keeps_the_old_one()
    {
        var w = new World();
        var user = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Users.ChangeResidenceAsync(user.Id, "Atlantis"));
        Assert.Equal(FakeGeocoder.Lincoln, (await w.Users.GetAsync(user.Id))!.ResidenceLocation);
    }

    [Fact]
    public async Task A_Residence_is_geocoded_once_when_registered_and_once_when_changed()
    {
        var w = new World();
        var user = await w.AddUserAsync("Olive");
        Assert.Equal(1, w.Geocoder.GeocodeCount);
        await w.Users.ChangeResidenceAsync(user.Id, "Waverly");
        Assert.Equal(2, w.Geocoder.GeocodeCount);
    }

    [Fact]
    public async Task Browsing_Tools_and_reserving_never_geocodes()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var borrower = await w.AddUserAsync("Ben", "Waverly");
        var callsAfterRegistering = w.Geocoder.GeocodeCount;

        await w.Tools.ListVisibleAsync(borrower.Id);
        await w.Tools.ListByOwnerAsync(owner.Id);
        await w.Users.GetAsync(borrower.Id);
        await w.Reservations.RequestAsync(borrower.Id, tool.Id, w.Day(2), w.Day(3));

        Assert.Equal(callsAfterRegistering, w.Geocoder.GeocodeCount);
    }

    [Fact]
    public async Task ChangeResidence_for_an_unknown_User_is_not_found()
        => await Assert.ThrowsAsync<NotFoundException>(() => new World().Users.ChangeResidenceAsync(Guid.NewGuid(), "Lincoln"));
}

public class ToolManagerTests
{
    [Fact]
    public async Task Add_requires_a_name()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Tools.AddAsync(owner.Id, "", "", Category.Garden, null));
    }

    [Fact]
    public async Task Add_for_an_unknown_Owner_is_not_found()
        => await Assert.ThrowsAsync<NotFoundException>(() => new World().Tools.AddAsync(Guid.NewGuid(), "Drill", "", Category.Garden, null));

    [Fact]
    public async Task Add_rejects_an_unknown_Category()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Tools.AddAsync(owner.Id, "Drill", "", (Category)99, null));
    }

    [Fact]
    public async Task Visible_Tools_exclude_the_Borrowers_own()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive");
        await w.AddToolAsync(olive);
        Assert.Empty(await w.Tools.ListVisibleAsync(olive.Id));
    }

    [Fact]
    public async Task Visible_Tools_include_those_inside_the_Radius()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive", "Lincoln");
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await w.AddToolAsync(olive, "Drill");

        var visible = await w.Tools.ListVisibleAsync(ben.Id);
        var listing = Assert.Single(visible);
        Assert.Equal("Drill", listing.Tool.Name);
        Assert.Equal("Olive", listing.OwnerName);
        Assert.InRange(listing.DistanceMiles, 10, 16);
    }

    [Fact]
    public async Task Visible_Tools_exclude_those_outside_the_Radius()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive", "Lincoln");
        var dan = await w.AddUserAsync("Dan", "Omaha");
        await w.AddToolAsync(olive);
        Assert.Empty(await w.Tools.ListVisibleAsync(dan.Id));
    }

    [Fact]
    public async Task Visible_Tools_are_sorted_nearest_first()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive", "Lincoln");
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var viewer = await w.AddUserAsync("Viewer", "Lincoln");
        await w.AddToolAsync(ben, "Far saw");        // about 13 miles from Lincoln
        await w.AddToolAsync(olive, "Near drill");   // 0 miles

        var names = (await w.Tools.ListVisibleAsync(viewer.Id)).Select(l => l.Tool.Name).ToList();
        Assert.Equal(["Near drill", "Far saw"], names);
    }

    [Fact]
    public async Task Moving_an_Owner_moves_their_Tools()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive", "Lincoln");
        var dan = await w.AddUserAsync("Dan", "Omaha");
        await w.AddToolAsync(olive);
        Assert.Empty(await w.Tools.ListVisibleAsync(dan.Id));

        await w.Users.ChangeResidenceAsync(olive.Id, "Waverly"); // Waverly is within 50 miles of Omaha
        Assert.Single(await w.Tools.ListVisibleAsync(dan.Id));
    }
}

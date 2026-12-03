using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class AvailabilityManagerTests
{
    [Fact]
    public async Task Owner_can_publish_a_Window()
    {
        var w = new World();
        var (_, tool, window) = await w.OwnerWithToolAndWindowAsync();
        Assert.Equal([window], await w.Windows.ListAsync(tool.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_publish_a_Window()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Windows.PublishAsync(ben.Id, tool.Id, w.Day(30), w.Day(31)));
    }

    [Fact]
    public async Task Publishing_for_an_unknown_Tool_is_not_found()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Windows.PublishAsync(olive.Id, Guid.NewGuid(), w.Day(1), w.Day(2)));
    }

    [Fact]
    public async Task A_Window_cannot_end_before_it_starts()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(40), w.Day(35)));
    }

    [Fact]
    public async Task A_Window_cannot_start_in_the_past()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(-1), w.Day(0)));
    }

    [Fact]
    public async Task A_Window_can_start_today()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        var tool = await w.AddToolAsync(owner);
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(0), w.Day(3));
    }

    [Fact]
    public async Task Windows_for_a_Tool_cannot_overlap()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync(); // days 1 to 20
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(20), w.Day(25)));
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(5), w.Day(6)));
    }

    [Fact]
    public async Task Adjacent_Windows_are_allowed()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync(); // days 1 to 20
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(21), w.Day(25));
        Assert.Equal(2, (await w.Windows.ListAsync(tool.Id)).Count);
    }

    [Fact]
    public async Task Windows_on_different_Tools_may_cover_the_same_days()
    {
        var w = new World();
        var (owner, _, _) = await w.OwnerWithToolAndWindowAsync();
        var other = await w.AddToolAsync(owner, "Saw");
        await w.Windows.PublishAsync(owner.Id, other.Id, w.Day(1), w.Day(20));
    }

    [Fact]
    public async Task A_Window_can_be_removed_when_nothing_is_held()
    {
        var w = new World();
        var (owner, tool, window) = await w.OwnerWithToolAndWindowAsync();
        await w.Windows.RemoveAsync(owner.Id, window.Id);
        Assert.Empty(await w.Windows.ListAsync(tool.Id));
    }

    [Fact]
    public async Task A_Window_cannot_be_removed_while_an_Accepted_Reservation_lies_inside_it()
    {
        var w = new World();
        var (owner, tool, window) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var reservation = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5));
        await w.Reservations.AcceptAsync(owner.Id, reservation.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.RemoveAsync(owner.Id, window.Id));
        Assert.Single(await w.Windows.ListAsync(tool.Id));
    }

    [Fact]
    public async Task A_Window_can_be_removed_when_only_a_Pending_Reservation_lies_inside_it()
    {
        var w = new World();
        var (owner, tool, window) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5));

        await w.Windows.RemoveAsync(owner.Id, window.Id);
        Assert.Empty(await w.Windows.ListAsync(tool.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_remove_a_Window()
    {
        var w = new World();
        var (_, _, window) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Windows.RemoveAsync(ben.Id, window.Id));
    }

    [Fact]
    public async Task Removing_an_unknown_Window_is_not_found()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Windows.RemoveAsync(olive.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task The_past_rule_follows_the_clock()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        var tool = await w.AddToolAsync(owner);

        w.Clock.AdvanceDays(10);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(-5), w.Day(2)));
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(1), w.Day(2));
    }
}

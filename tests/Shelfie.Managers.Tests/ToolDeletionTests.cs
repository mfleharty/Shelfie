using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class ToolDeletionTests
{
    private static async Task<Reservation> AcceptedAsync(World w, Guid ownerId, Guid borrowerId, Guid toolId, int start, int end)
    {
        var requested = await w.Reservations.RequestAsync(borrowerId, toolId, w.Day(start), w.Day(end));
        return await w.Reservations.AcceptAsync(ownerId, requested.Id);
    }

    [Fact]
    public async Task An_Owner_can_delete_their_Tool()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Empty(await w.Tools.ListByOwnerAsync(owner.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_delete_a_Tool()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");

        await Assert.ThrowsAsync<ForbiddenException>(() => w.Tools.DeleteAsync(ben.Id, tool.Id));
        Assert.Equal([tool], await w.Tools.ListByOwnerAsync(owner.Id));
    }

    [Fact]
    public async Task Deleting_an_unknown_Tool_is_not_found()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Tools.DeleteAsync(olive.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task A_deleted_Tool_cannot_be_deleted_again()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        await w.Tools.DeleteAsync(owner.Id, tool.Id);
        await Assert.ThrowsAsync<NotFoundException>(() => w.Tools.DeleteAsync(owner.Id, tool.Id));
    }

    [Fact]
    public async Task A_deleted_Tool_is_no_longer_visible_to_Borrowers()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        Assert.Single(await w.Tools.ListVisibleAsync(ben.Id));

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Empty(await w.Tools.ListVisibleAsync(ben.Id));
    }

    [Fact]
    public async Task A_deleted_Tool_cannot_be_reserved()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        await Assert.ThrowsAsync<NotFoundException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5)));
    }

    [Fact]
    public async Task Deleting_is_refused_while_an_Accepted_Reservation_has_not_ended()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await AcceptedAsync(w, owner.Id, ben.Id, tool.Id, 3, 5);

        var e = await Assert.ThrowsAsync<RuleViolationException>(() => w.Tools.DeleteAsync(owner.Id, tool.Id));

        Assert.Contains("Cancel it first", e.Message);
        Assert.Equal([tool], await w.Tools.ListByOwnerAsync(owner.Id));
    }

    [Fact]
    public async Task Deleting_is_refused_on_the_last_day_of_an_Accepted_Reservation()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await AcceptedAsync(w, owner.Id, ben.Id, tool.Id, 3, 5);
        w.Clock.AdvanceDays(5);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Tools.DeleteAsync(owner.Id, tool.Id));
    }

    [Fact]
    public async Task Deleting_is_allowed_once_every_Accepted_Reservation_has_ended()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var accepted = await AcceptedAsync(w, owner.Id, ben.Id, tool.Id, 3, 5);
        w.Clock.AdvanceDays(6);

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Empty(await w.Tools.ListByOwnerAsync(owner.Id));
        Assert.Equal([accepted], await w.Reservations.ListForBorrowerAsync(ben.Id));
    }

    [Fact]
    public async Task Pending_Reservations_are_declined_when_the_Tool_is_deleted()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Waverly");
        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5));
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(4), w.Day(8));

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        var all = await w.Reservations.ListForToolAsync(tool.Id);
        Assert.Equal(2, all.Count);
        Assert.All(all, r => Assert.Equal(ReservationStatus.Declined, r.Status));
    }

    [Fact]
    public async Task Past_Reservations_are_kept_when_the_Tool_is_deleted()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var accepted = await AcceptedAsync(w, owner.Id, ben.Id, tool.Id, 1, 2);
        var requested = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(4), w.Day(5));
        var declined = await w.Reservations.DeclineAsync(owner.Id, requested.Id);
        w.Clock.AdvanceDays(3);

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Equal([accepted, declined], await w.Reservations.ListForBorrowerAsync(ben.Id));
    }

    [Fact]
    public async Task The_Availability_Windows_are_deleted_with_the_Tool()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(30), w.Day(35));

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Empty(await w.Windows.ListAsync(tool.Id));
    }

    [Fact]
    public async Task Deleting_one_Tool_leaves_the_Owners_other_Tools_alone()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var saw = await w.AddToolAsync(owner, "Saw");
        var sawWindow = await w.Windows.PublishAsync(owner.Id, saw.Id, w.Day(1), w.Day(5));

        await w.Tools.DeleteAsync(owner.Id, tool.Id);

        Assert.Equal([saw], await w.Tools.ListByOwnerAsync(owner.Id));
        Assert.Equal([sawWindow], await w.Windows.ListAsync(saw.Id));
    }
}

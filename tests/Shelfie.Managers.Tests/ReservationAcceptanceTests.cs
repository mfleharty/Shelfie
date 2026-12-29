using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class ReservationAcceptanceTests
{
    private static async Task<ReservationStatus> StatusOfAsync(World w, Reservation r)
        => (await w.Reservations.ListForToolAsync(r.ToolId)).Single(x => x.Id == r.Id).Status;

    [Fact]
    public async Task Accepting_a_Reservation_declines_every_overlapping_Pending_one()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        var dan = await w.AddUserAsync("Dan", "Lincoln");

        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var overlapsEnd = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8));
        var overlapsStart = await w.Reservations.RequestAsync(dan.Id, tool.Id, w.Day(1), w.Day(3));

        var result = await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        Assert.Equal(ReservationStatus.Accepted, result.Status);
        Assert.Equal(ReservationStatus.Accepted, await StatusOfAsync(w, accepted));
        Assert.Equal(ReservationStatus.Declined, await StatusOfAsync(w, overlapsEnd));
        Assert.Equal(ReservationStatus.Declined, await StatusOfAsync(w, overlapsStart));
    }

    [Fact]
    public async Task A_Pending_Reservation_sharing_one_day_with_the_Accepted_one_is_Declined()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var competing = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(6), w.Day(15));

        await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        Assert.Equal(ReservationStatus.Declined, await StatusOfAsync(w, competing));
    }

    [Fact]
    public async Task Non_overlapping_and_adjacent_Pending_Reservations_stay_Pending()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var separate = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(12), w.Day(14));
        var dayAfter = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(7), w.Day(9));
        var dayBefore = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(1), w.Day(2));

        await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        Assert.Equal(ReservationStatus.Pending, await StatusOfAsync(w, separate));
        Assert.Equal(ReservationStatus.Pending, await StatusOfAsync(w, dayAfter));
        Assert.Equal(ReservationStatus.Pending, await StatusOfAsync(w, dayBefore));
    }

    [Fact]
    public async Task Pending_Reservations_for_another_Tool_on_the_same_days_stay_Pending()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var saw = await w.AddToolAsync(owner, "Saw");
        await w.Windows.PublishAsync(owner.Id, saw.Id, w.Day(1), w.Day(20));
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var otherTool = await w.Reservations.RequestAsync(cara.Id, saw.Id, w.Day(3), w.Day(6));

        await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        Assert.Equal(ReservationStatus.Pending, await StatusOfAsync(w, otherTool));
    }

    [Fact]
    public async Task Accepting_leaves_Reservations_that_are_no_longer_Pending_as_they_were()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var cancelled = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(4), w.Day(5));
        await w.Reservations.CancelAsync(cara.Id, cancelled.Id);
        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));

        await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        Assert.Equal(ReservationStatus.Cancelled, await StatusOfAsync(w, cancelled));
    }

    [Fact]
    public async Task A_declined_Borrower_sees_their_Reservation_as_Declined()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var accepted = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8));

        await w.Reservations.AcceptAsync(owner.Id, accepted.Id);

        var mine = Assert.Single(await w.Reservations.ListForBorrowerAsync(cara.Id));
        Assert.Equal(ReservationStatus.Declined, mine.Status);
    }
}

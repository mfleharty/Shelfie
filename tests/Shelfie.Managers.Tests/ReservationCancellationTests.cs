using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class ReservationCancellationTests
{
    private static async Task<(World W, User Owner, User Borrower, Tool Tool, Reservation Reservation)> AcceptedAsync(int startDay = 5, int endDay = 7)
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(startDay), w.Day(endDay));
        var accepted = await w.Reservations.AcceptAsync(owner.Id, r.Id);
        return (w, owner, ben, tool, accepted);
    }

    [Fact]
    public async Task The_Borrower_can_cancel_an_Accepted_Reservation()
    {
        var (w, _, ben, _, r) = await AcceptedAsync();
        var cancelled = await w.Reservations.CancelAsync(ben.Id, r.Id);
        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.Equal(ReservationStatus.Cancelled, Assert.Single(await w.Reservations.ListForBorrowerAsync(ben.Id)).Status);
    }

    [Fact]
    public async Task The_Owner_can_cancel_an_Accepted_Reservation()
    {
        var (w, owner, _, _, r) = await AcceptedAsync();
        Assert.Equal(ReservationStatus.Cancelled, (await w.Reservations.CancelAsync(owner.Id, r.Id)).Status);
    }

    [Fact]
    public async Task Cancelling_frees_the_days_for_another_Borrower()
    {
        var (w, owner, ben, tool, r) = await AcceptedAsync();
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        await w.Reservations.CancelAsync(ben.Id, r.Id);

        var again = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(7));
        Assert.Equal(ReservationStatus.Accepted, (await w.Reservations.AcceptAsync(owner.Id, again.Id)).Status);
    }

    [Fact]
    public async Task An_Accepted_Reservation_can_be_cancelled_on_the_day_before_its_first_day()
    {
        var (w, _, ben, _, r) = await AcceptedAsync(startDay: 5);
        w.Clock.AdvanceDays(4); // today is the day before the first day
        Assert.Equal(ReservationStatus.Cancelled, (await w.Reservations.CancelAsync(ben.Id, r.Id)).Status);
    }

    [Fact]
    public async Task An_Accepted_Reservation_cannot_be_cancelled_on_its_first_day()
    {
        var (w, owner, ben, _, r) = await AcceptedAsync(startDay: 5);
        w.Clock.AdvanceDays(5);

        var e = await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
        Assert.Contains("one day before its first day", e.Message);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(owner.Id, r.Id));
    }

    [Fact]
    public async Task An_Accepted_Reservation_cannot_be_cancelled_once_it_has_started()
    {
        var (w, _, ben, _, r) = await AcceptedAsync(startDay: 5, endDay: 10);
        w.Clock.AdvanceDays(7);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
    }

    [Fact]
    public async Task The_Borrower_can_cancel_a_Pending_Reservation()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        Assert.Equal(ReservationStatus.Cancelled, (await w.Reservations.CancelAsync(ben.Id, r.Id)).Status);
    }

    [Fact]
    public async Task A_Pending_Reservation_has_no_cutoff_for_its_Borrower()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        w.Clock.AdvanceDays(3); // its first day
        Assert.Equal(ReservationStatus.Cancelled, (await w.Reservations.CancelAsync(ben.Id, r.Id)).Status);
    }

    [Fact]
    public async Task The_Owner_declines_rather_than_cancels_a_Pending_Reservation()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(owner.Id, r.Id));
    }

    [Fact]
    public async Task A_Pending_Reservation_cancelled_by_its_Borrower_can_no_longer_be_answered()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await w.Reservations.CancelAsync(ben.Id, r.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.AcceptAsync(owner.Id, r.Id));
    }

    [Fact]
    public async Task Only_the_Owner_or_the_Borrower_can_cancel()
    {
        var (w, _, _, _, r) = await AcceptedAsync();
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.CancelAsync(cara.Id, r.Id));
    }

    [Fact]
    public async Task A_Cancelled_Reservation_cannot_be_cancelled_again()
    {
        var (w, _, ben, _, r) = await AcceptedAsync();
        await w.Reservations.CancelAsync(ben.Id, r.Id);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
    }

    [Fact]
    public async Task A_Declined_Reservation_cannot_be_cancelled()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await w.Reservations.DeclineAsync(owner.Id, r.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
    }

    [Fact]
    public async Task Cancelling_an_unknown_Reservation_is_not_found()
    {
        var w = new World();
        var ben = await w.AddUserAsync("Ben");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Reservations.CancelAsync(ben.Id, Guid.NewGuid()));
    }
}

using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Models;
using Shelfie.Managers.Tests.Fakes;

namespace Shelfie.Managers.Tests;

public class ReservationManagerTests
{
    [Fact]
    public async Task A_request_creates_a_Pending_Reservation()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");

        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5));

        Assert.Equal(ReservationStatus.Pending, r.Status);
        Assert.Equal(ben.Id, r.BorrowerId);
        Assert.Equal(w.Day(3), r.StartDate);
        Assert.Equal(w.Day(5), r.EndDate);
    }

    [Fact]
    public async Task A_single_day_Reservation_is_allowed()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(3));
    }

    [Fact]
    public async Task A_Reservation_can_use_the_whole_Window()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(1), w.Day(20));
    }

    [Fact]
    public async Task A_Borrower_cannot_reserve_their_own_Tool()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(owner.Id, tool.Id, w.Day(3), w.Day(4)));
    }

    [Fact]
    public async Task A_Reservation_cannot_end_before_it_starts()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(5), w.Day(3)));
    }

    [Fact]
    public async Task A_Reservation_cannot_start_in_the_past()
    {
        var w = new World();
        var owner = await w.AddUserAsync("Olive");
        var tool = await w.AddToolAsync(owner);
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(0), w.Day(20));
        var ben = await w.AddUserAsync("Ben", "Waverly");

        w.Clock.AdvanceDays(2); // the Window now starts in the past
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(-1), w.Day(3)));
    }

    [Fact]
    public async Task A_Reservation_outside_the_Radius_is_refused()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync("Lincoln");
        var dan = await w.AddUserAsync("Dan", "Omaha");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(dan.Id, tool.Id, w.Day(3), w.Day(4)));
    }

    [Fact]
    public async Task A_Reservation_outside_any_Window_is_refused()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync(); // days 1 to 20
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(25), w.Day(26)));
    }

    [Fact]
    public async Task A_Reservation_sticking_out_of_its_Window_is_refused()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync(); // days 1 to 20
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(19), w.Day(22)));
    }

    [Fact]
    public async Task A_Reservation_cannot_span_two_adjacent_Windows()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync(); // days 1 to 20
        await w.Windows.PublishAsync(owner.Id, tool.Id, w.Day(21), w.Day(30));
        var ben = await w.AddUserAsync("Ben", "Waverly");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(19), w.Day(22)));
    }

    [Fact]
    public async Task Requesting_an_unknown_Tool_is_not_found()
    {
        var w = new World();
        var ben = await w.AddUserAsync("Ben");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Reservations.RequestAsync(ben.Id, Guid.NewGuid(), w.Day(1), w.Day(2)));
    }

    [Fact]
    public async Task Accepting_holds_the_days_so_others_cannot_request_them()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var accepted = await w.Reservations.AcceptAsync(owner.Id, r.Id);

        Assert.Equal(ReservationStatus.Accepted, accepted.Status);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8)));
    }

    [Fact]
    public async Task Days_next_to_an_Accepted_Reservation_stay_bookable()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        await w.Reservations.AcceptAsync(owner.Id, r.Id);

        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(7), w.Day(9));
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(1), w.Day(2));
    }

    [Fact]
    public async Task Overlapping_Pending_requests_may_coexist()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8));

        Assert.Equal(2, (await w.Reservations.ListForToolAsync(tool.Id)).Count);
    }

    [Fact]
    public async Task A_competing_Pending_request_cannot_be_accepted_once_the_days_are_held()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");

        var first = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(6));
        var second = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8));
        await w.Reservations.AcceptAsync(owner.Id, first.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.AcceptAsync(owner.Id, second.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_accept()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.AcceptAsync(ben.Id, r.Id));
    }

    [Fact]
    public async Task Only_the_Owner_can_decline()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.DeclineAsync(ben.Id, r.Id));
    }

    [Fact]
    public async Task Declining_frees_nothing_and_marks_the_Reservation_Declined()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        var declined = await w.Reservations.DeclineAsync(owner.Id, r.Id);
        Assert.Equal(ReservationStatus.Declined, declined.Status);

        // A Declined Reservation holds no days.
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(3), w.Day(4));
    }

    [Fact]
    public async Task A_Reservation_can_only_be_answered_once()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        await w.Reservations.AcceptAsync(owner.Id, r.Id);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.AcceptAsync(owner.Id, r.Id));
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.DeclineAsync(owner.Id, r.Id));
    }

    [Fact]
    public async Task Answering_an_unknown_Reservation_is_not_found()
    {
        var w = new World();
        var olive = await w.AddUserAsync("Olive");
        await Assert.ThrowsAsync<NotFoundException>(() => w.Reservations.AcceptAsync(olive.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Borrowers_see_their_own_Reservations()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(8), w.Day(9));

        var mine = await w.Reservations.ListForBorrowerAsync(ben.Id);
        Assert.Equal(ben.Id, Assert.Single(mine).BorrowerId);
    }

    private static async Task<(World W, User Owner, User Ben, Tool Tool, Reservation Accepted)> AcceptedReservationAsync()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(5), w.Day(8));
        var accepted = await w.Reservations.AcceptAsync(owner.Id, r.Id);
        return (w, owner, ben, tool, accepted);
    }

    [Fact]
    public async Task An_Owner_can_cancel_an_Accepted_Reservation_before_the_Cancellation_Cutoff()
    {
        var (w, owner, _, _, r) = await AcceptedReservationAsync();
        w.Clock.AdvanceDays(2); // two days before the Cancellation Cutoff

        var cancelled = await w.Reservations.CancelAsync(owner.Id, r.Id);

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
        Assert.Equal(ReservationStatus.Cancelled, Assert.Single(await w.Reservations.ListForBorrowerAsync(r.BorrowerId)).Status);
    }

    [Fact]
    public async Task A_Borrower_can_cancel_an_Accepted_Reservation_on_the_Cancellation_Cutoff()
    {
        var (w, _, ben, _, r) = await AcceptedReservationAsync(); // first day is day 5
        w.Clock.AdvanceDays(4); // today is the day before its first day

        var cancelled = await w.Reservations.CancelAsync(ben.Id, r.Id);

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task Cancelling_an_Accepted_Reservation_after_the_Cancellation_Cutoff_is_refused()
    {
        var (w, owner, ben, _, r) = await AcceptedReservationAsync(); // first day is day 5
        w.Clock.AdvanceDays(5); // today is its first day

        var ex = await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
        Assert.Contains("day before its first day", ex.Message);
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(owner.Id, r.Id));
        Assert.Equal(ReservationStatus.Accepted, Assert.Single(await w.Reservations.ListForBorrowerAsync(ben.Id)).Status);
    }

    [Fact]
    public async Task A_Cancelled_Reservation_frees_its_days_so_another_Borrowers_Reservation_for_those_days_can_be_Accepted()
    {
        var (w, owner, ben, tool, r) = await AcceptedReservationAsync();
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8)));

        await w.Reservations.CancelAsync(ben.Id, r.Id);
        var caras = await w.Reservations.RequestAsync(cara.Id, tool.Id, w.Day(5), w.Day(8));
        var accepted = await w.Reservations.AcceptAsync(owner.Id, caras.Id);

        Assert.Equal(ReservationStatus.Accepted, accepted.Status);
    }

    [Fact]
    public async Task A_Borrower_can_cancel_a_Pending_Reservation_on_its_first_day()
    {
        var w = new World();
        var (_, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        w.Clock.AdvanceDays(3); // today is its first day, past where an Accepted one's cutoff would be

        var cancelled = await w.Reservations.CancelAsync(ben.Id, r.Id);

        Assert.Equal(ReservationStatus.Cancelled, cancelled.Status);
    }

    [Fact]
    public async Task An_Owner_cannot_cancel_a_Pending_Reservation()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));

        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.CancelAsync(owner.Id, r.Id));
        Assert.Equal(ReservationStatus.Pending, Assert.Single(await w.Reservations.ListForBorrowerAsync(ben.Id)).Status);
    }

    [Fact]
    public async Task A_User_who_is_neither_the_Owner_nor_the_Borrower_cannot_cancel()
    {
        var (w, _, ben, tool, accepted) = await AcceptedReservationAsync();
        var cara = await w.AddUserAsync("Cara", "Lincoln");
        var pending = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(10), w.Day(11));

        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.CancelAsync(cara.Id, accepted.Id));
        await Assert.ThrowsAsync<ForbiddenException>(() => w.Reservations.CancelAsync(cara.Id, pending.Id));
    }

    [Fact]
    public async Task A_Declined_Reservation_cannot_be_Cancelled()
    {
        var w = new World();
        var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
        var ben = await w.AddUserAsync("Ben", "Waverly");
        var r = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(4));
        await w.Reservations.DeclineAsync(owner.Id, r.Id);

        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(ben.Id, r.Id));
        await Assert.ThrowsAsync<RuleViolationException>(() => w.Reservations.CancelAsync(owner.Id, r.Id));
    }

    [Fact]
    public async Task A_Cancelled_Reservation_cannot_be_Cancelled_again()
    {
        var (w, _, ben, _, r) = await AcceptedReservationAsync();
        await w.Reservations.CancelAsync(ben.Id, r.Id);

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

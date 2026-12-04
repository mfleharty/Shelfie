using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Shelfie.Contracts.Models;
using Shelfie.Contracts.Requests;

namespace Shelfie.API.Tests;

public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string LoginHeader = "X-Shelfie-User";

    private HttpClient Client(User? as_ = null)
    {
        var client = factory.CreateClient();
        if (as_ is not null) client.DefaultRequestHeaders.Add(LoginHeader, as_.Id.ToString());
        return client;
    }

    private async Task<User> RegisterAsync(string name, string address)
    {
        var response = await Client().PostAsJsonAsync("/api/users", new RegisterUserRequest(name, $"{name}@example.com", address));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<User>())!;
    }

    private async Task<DateOnly> TodayAsync()
        => (await Client().GetFromJsonAsync<DemoClockStatus>("/api/demo/clock"))!.Today;

    /// <summary>An Owner in Lincoln with a Tool that has a Window from tomorrow for 20 days.</summary>
    private async Task<(User Owner, Tool Tool, DateOnly Today)> OwnerWithToolAsync(string suffix)
    {
        var owner = await RegisterAsync($"Owner{suffix}", "Lincoln NE 68502");
        var tool = await (await Client(owner).PostAsJsonAsync("/api/tools", new AddToolRequest("Drill", "18V", Category.PowerTools, null)))
            .Content.ReadFromJsonAsync<Tool>();
        var today = await TodayAsync();
        var window = await Client(owner).PostAsJsonAsync($"/api/tools/{tool!.Id}/windows", new PublishWindowRequest(today.AddDays(1), today.AddDays(20)));
        Assert.Equal(HttpStatusCode.Created, window.StatusCode);
        return (owner, tool, today);
    }

    private async Task<Reservation> RequestAsync(User borrower, Tool tool, DateOnly start, DateOnly end)
    {
        var response = await Client(borrower).PostAsJsonAsync($"/api/tools/{tool.Id}/reservations", new RequestReservationRequest(start, end));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<Reservation>())!;
    }

    [Fact]
    public async Task Health_check_reports_healthy()
    {
        var response = await Client().GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Swagger_document_is_served()
        => Assert.Equal(HttpStatusCode.OK, (await Client().GetAsync("/swagger/v1/swagger.json")).StatusCode);

    [Fact]
    public async Task Listing_Tools_without_signing_in_is_unauthorized()
        => Assert.Equal(HttpStatusCode.Unauthorized, (await Client().GetAsync("/api/tools")).StatusCode);

    [Fact]
    public async Task A_malformed_login_header_is_unauthorized()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(LoginHeader, "not-a-guid");
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tools")).StatusCode);
    }

    [Fact]
    public async Task Users_can_be_listed_without_signing_in()
    {
        await RegisterAsync("Lister", "Lincoln NE 68502");
        var users = await Client().GetFromJsonAsync<List<User>>("/api/users");
        Assert.Contains(users!, u => u.Name == "Lister");
    }

    [Fact]
    public async Task Registering_with_an_unresolvable_address_is_a_rule_violation()
    {
        var response = await Client().PostAsJsonAsync("/api/users", new RegisterUserRequest("Nobody", "n@example.com", "Atlantis"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task A_missing_User_is_not_found()
        => Assert.Equal(HttpStatusCode.NotFound, (await Client().GetAsync($"/api/users/{Guid.NewGuid()}")).StatusCode);

    [Fact]
    public async Task Tools_are_visible_only_within_the_Radius()
    {
        var (_, tool, _) = await OwnerWithToolAsync("Radius");
        var near = await RegisterAsync("NearBorrower", "Waverly NE 68462");
        var far = await RegisterAsync("FarBorrower", "Omaha NE 68102");

        var nearTools = await Client(near).GetFromJsonAsync<List<ToolListing>>("/api/tools");
        var farTools = await Client(far).GetFromJsonAsync<List<ToolListing>>("/api/tools");

        Assert.Contains(nearTools!, l => l.Tool.Id == tool.Id);
        Assert.DoesNotContain(farTools!, l => l.Tool.Id == tool.Id);
    }

    [Fact]
    public async Task A_Reservation_goes_from_request_to_accepted()
    {
        var (owner, tool, today) = await OwnerWithToolAsync("Flow");
        var borrower = await RegisterAsync("FlowBorrower", "Waverly NE 68462");

        var request = await Client(borrower).PostAsJsonAsync($"/api/tools/{tool.Id}/reservations",
            new RequestReservationRequest(today.AddDays(3), today.AddDays(5)));
        Assert.Equal(HttpStatusCode.Created, request.StatusCode);
        var reservation = (await request.Content.ReadFromJsonAsync<Reservation>())!;
        Assert.Equal(ReservationStatus.Pending, reservation.Status);

        var incoming = await Client(owner).GetFromJsonAsync<List<IncomingReservation>>("/api/reservations/incoming");
        var item = Assert.Single(incoming!, i => i.Reservation.Id == reservation.Id);
        Assert.Equal("FlowBorrower", item.BorrowerName);

        var accept = await Client(owner).PostAsync($"/api/reservations/{reservation.Id}/accept", null);
        Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
        Assert.Equal(ReservationStatus.Accepted, (await accept.Content.ReadFromJsonAsync<Reservation>())!.Status);

        var mine = await Client(borrower).GetFromJsonAsync<List<Reservation>>("/api/reservations/mine");
        Assert.Equal(ReservationStatus.Accepted, Assert.Single(mine!).Status);
    }

    [Fact]
    public async Task A_non_Owner_cannot_accept_a_Reservation()
    {
        var (_, tool, today) = await OwnerWithToolAsync("Forbid");
        var borrower = await RegisterAsync("ForbidBorrower", "Waverly NE 68462");
        var reservation = await (await Client(borrower).PostAsJsonAsync($"/api/tools/{tool.Id}/reservations",
            new RequestReservationRequest(today.AddDays(3), today.AddDays(4)))).Content.ReadFromJsonAsync<Reservation>();

        var response = await Client(borrower).PostAsync($"/api/reservations/{reservation!.Id}/accept", null);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Requesting_days_outside_a_Window_is_a_rule_violation()
    {
        var (_, tool, today) = await OwnerWithToolAsync("Outside");
        var borrower = await RegisterAsync("OutsideBorrower", "Waverly NE 68462");

        var response = await Client(borrower).PostAsJsonAsync($"/api/tools/{tool.Id}/reservations",
            new RequestReservationRequest(today.AddDays(40), today.AddDays(41)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Overlapping_Windows_are_a_rule_violation()
    {
        var (owner, tool, today) = await OwnerWithToolAsync("Overlap");
        var response = await Client(owner).PostAsJsonAsync($"/api/tools/{tool.Id}/windows",
            new PublishWindowRequest(today.AddDays(5), today.AddDays(8)));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task A_Window_can_be_removed_by_its_Owner()
    {
        var (owner, tool, _) = await OwnerWithToolAsync("Remove");
        var windows = await Client(owner).GetFromJsonAsync<List<AvailabilityWindow>>($"/api/tools/{tool.Id}/windows");
        var window = Assert.Single(windows!);

        var response = await Client(owner).DeleteAsync($"/api/windows/{window.Id}");
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await Client(owner).GetFromJsonAsync<List<AvailabilityWindow>>($"/api/tools/{tool.Id}/windows"))!);
    }

    [Fact]
    public async Task Changing_Residence_works_and_moves_the_Tools_out_of_range()
    {
        var (owner, tool, _) = await OwnerWithToolAsync("Mover");
        var borrower = await RegisterAsync("MoverBorrower", "Waverly NE 68462");
        Assert.Contains((await Client(borrower).GetFromJsonAsync<List<ToolListing>>("/api/tools"))!, l => l.Tool.Id == tool.Id);

        var move = await Client(owner).PutAsJsonAsync("/api/users/me/residence", new ChangeResidenceRequest("Kansas City MO 64105"));
        Assert.Equal(HttpStatusCode.OK, move.StatusCode);

        Assert.DoesNotContain((await Client(borrower).GetFromJsonAsync<List<ToolListing>>("/api/tools"))!, l => l.Tool.Id == tool.Id);
    }

    [Fact]
    public async Task A_Borrower_cancels_their_Pending_Reservation()
    {
        var (_, tool, today) = await OwnerWithToolAsync("CancelPending");
        var borrower = await RegisterAsync("CancelPendingBorrower", "Waverly NE 68462");
        var reservation = await RequestAsync(borrower, tool, today.AddDays(3), today.AddDays(4));

        var response = await Client(borrower).PostAsync($"/api/reservations/{reservation.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ReservationStatus.Cancelled, (await response.Content.ReadFromJsonAsync<Reservation>())!.Status);
    }

    [Fact]
    public async Task Cancelling_an_Accepted_Reservation_after_the_Cancellation_Cutoff_is_a_rule_violation()
    {
        var (owner, tool, today) = await OwnerWithToolAsync("CancelLate");
        var borrower = await RegisterAsync("CancelLateBorrower", "Waverly NE 68462");
        var start = today.AddDays(2);
        var reservation = await RequestAsync(borrower, tool, start, start.AddDays(1));
        Assert.Equal(HttpStatusCode.OK, (await Client(owner).PostAsync($"/api/reservations/{reservation.Id}/accept", null)).StatusCode);

        // The demo clock is shared by every test on this factory, so put it back however this test ends.
        try
        {
            var setClock = await Client().PostAsJsonAsync("/api/demo/clock", new SetDemoClockRequest(start, null));
            Assert.Equal(HttpStatusCode.OK, setClock.StatusCode);

            var response = await Client(borrower).PostAsync($"/api/reservations/{reservation.Id}/cancel", null);

            Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("An Accepted Reservation can only be Cancelled up to the day before its first day.", problem!.Detail);
        }
        finally
        {
            await Client().DeleteAsync("/api/demo/clock");
        }
    }

    [Fact]
    public async Task A_User_who_is_neither_Owner_nor_Borrower_cannot_cancel_a_Reservation()
    {
        var (_, tool, today) = await OwnerWithToolAsync("CancelStranger");
        var borrower = await RegisterAsync("CancelStrangerBorrower", "Waverly NE 68462");
        var stranger = await RegisterAsync("CancelStranger", "Waverly NE 68462");
        var reservation = await RequestAsync(borrower, tool, today.AddDays(3), today.AddDays(4));

        var response = await Client(stranger).PostAsync($"/api/reservations/{reservation.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Cancelling_a_Reservation_without_signing_in_is_unauthorized()
    {
        var (_, tool, today) = await OwnerWithToolAsync("CancelAnon");
        var borrower = await RegisterAsync("CancelAnonBorrower", "Waverly NE 68462");
        var reservation = await RequestAsync(borrower, tool, today.AddDays(3), today.AddDays(4));

        var response = await Client().PostAsync($"/api/reservations/{reservation.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_demo_clock_can_advance_and_reset()
    {
        var before = await TodayAsync();

        var advanced = await (await Client().PostAsJsonAsync("/api/demo/clock", new SetDemoClockRequest(null, 3)))
            .Content.ReadFromJsonAsync<DemoClockStatus>();
        Assert.True(advanced!.IsSimulated);
        Assert.Equal(before.AddDays(3), advanced.Today);

        var reset = await (await Client().DeleteAsync("/api/demo/clock")).Content.ReadFromJsonAsync<DemoClockStatus>();
        Assert.False(reset!.IsSimulated);
        Assert.Equal(before, reset.Today);
    }

    [Fact]
    public async Task The_demo_clock_needs_exactly_one_instruction()
    {
        var response = await Client().PostAsJsonAsync("/api/demo/clock", new SetDemoClockRequest(null, null));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

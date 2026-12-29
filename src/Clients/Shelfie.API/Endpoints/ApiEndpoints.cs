using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;
using Shelfie.Contracts.Requests;

namespace Shelfie.API.Endpoints;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapShelfieApi(this IEndpointRouteBuilder app)
    {
        MapUsers(app.MapGroup("/api/users").WithTags("Users"));
        MapTools(app.MapGroup("/api/tools").WithTags("Tools"));
        MapPhotos(app.MapGroup("/api").WithTags("Photos"));
        MapWindows(app.MapGroup("/api").WithTags("Availability Windows"));
        MapReservations(app.MapGroup("/api").WithTags("Reservations"));
        return app;
    }

    // Users: listing and registering are open so the "pick a user" login has something to pick from.
    private static void MapUsers(RouteGroupBuilder g)
    {
        g.MapGet("/", (IUserManager users, CancellationToken ct) => users.ListAsync(ct));

        g.MapGet("/{id:guid}", async (Guid id, IUserManager users, CancellationToken ct)
            => await users.GetAsync(id, ct) is { } user ? Results.Ok(user) : Results.NotFound());

        g.MapPost("/", async (RegisterUserRequest r, IUserManager users, CancellationToken ct) =>
        {
            var user = await users.RegisterAsync(r.Name, r.Email, r.ResidenceAddress, ct);
            return Results.Created($"/api/users/{user.Id}", user);
        });

        g.MapPut("/me/residence", async (ChangeResidenceRequest r, CurrentUser me, IUserManager users, CancellationToken ct)
            => await users.ChangeResidenceAsync(me.RequireId(), r.ResidenceAddress, ct));
    }

    private static void MapTools(RouteGroupBuilder g)
    {
        // Tools within the Radius of the caller's Residence.
        g.MapGet("/", (CurrentUser me, IToolManager tools, CancellationToken ct)
            => tools.ListVisibleAsync(me.RequireId(), ct));

        g.MapGet("/mine", (CurrentUser me, IToolManager tools, CancellationToken ct)
            => tools.ListByOwnerAsync(me.RequireId(), ct));

        g.MapPost("/", async (AddToolRequest r, CurrentUser me, IToolManager tools, CancellationToken ct) =>
        {
            var tool = await tools.AddAsync(me.RequireId(), r.Name, r.Description, r.Category, r.PhotoUrl, ct);
            return Results.Created($"/api/tools/{tool.Id}", tool);
        });

        g.MapDelete("/{toolId:guid}", async (Guid toolId, CurrentUser me, IToolManager tools, CancellationToken ct) =>
        {
            await tools.DeleteAsync(me.RequireId(), toolId, ct);
            return Results.NoContent();
        });
    }

    private static void MapPhotos(RouteGroupBuilder g)
    {
        g.MapGet("/tools/{toolId:guid}/photos", (Guid toolId, IToolPhotoManager photos, CancellationToken ct)
            => photos.ListAsync(toolId, ct));

        // Open, like the Tool's Windows, so an <img> tag can load it without the login header.
        g.MapGet("/photos/{photoId:guid}/content", async (Guid photoId, IToolPhotoManager photos, CancellationToken ct) =>
        {
            var content = await photos.GetContentAsync(photoId, ct);
            return Results.File(content.Bytes, content.ContentType);
        });

        g.MapPost("/tools/{toolId:guid}/photos", async (Guid toolId, IFormFile file, CurrentUser me, IToolPhotoManager photos, CancellationToken ct) =>
        {
            await using var content = file.OpenReadStream();
            var photo = await photos.UploadAsync(me.RequireId(), toolId, file.FileName, content, ct);
            return Results.Created($"/api/photos/{photo.Id}/content", photo);
        })
        // The fake login travels in a header, not a cookie, so there is no cross-site form to guard against.
        .DisableAntiforgery();

        g.MapPut("/photos/{photoId:guid}/thumbnail", (Guid photoId, CurrentUser me, IToolPhotoManager photos, CancellationToken ct)
            => photos.MakeThumbnailAsync(me.RequireId(), photoId, ct));

        g.MapDelete("/photos/{photoId:guid}", async (Guid photoId, CurrentUser me, IToolPhotoManager photos, CancellationToken ct) =>
        {
            await photos.DeleteAsync(me.RequireId(), photoId, ct);
            return Results.NoContent();
        });
    }

    private static void MapWindows(RouteGroupBuilder g)
    {
        g.MapGet("/tools/{toolId:guid}/windows", (Guid toolId, IAvailabilityManager windows, CancellationToken ct)
            => windows.ListAsync(toolId, ct));

        g.MapPost("/tools/{toolId:guid}/windows", async (Guid toolId, PublishWindowRequest r, CurrentUser me, IAvailabilityManager windows, CancellationToken ct) =>
        {
            var window = await windows.PublishAsync(me.RequireId(), toolId, r.StartDate, r.EndDate, ct);
            return Results.Created($"/api/tools/{toolId}/windows", window);
        });

        g.MapDelete("/windows/{windowId:guid}", async (Guid windowId, CurrentUser me, IAvailabilityManager windows, CancellationToken ct) =>
        {
            await windows.RemoveAsync(me.RequireId(), windowId, ct);
            return Results.NoContent();
        });
    }

    private static void MapReservations(RouteGroupBuilder g)
    {
        // All Reservations on a Tool, so the calendar can show held days.
        g.MapGet("/tools/{toolId:guid}/reservations", (Guid toolId, IReservationManager reservations, CancellationToken ct)
            => reservations.ListForToolAsync(toolId, ct));

        g.MapPost("/tools/{toolId:guid}/reservations", async (Guid toolId, RequestReservationRequest r, CurrentUser me, IReservationManager reservations, CancellationToken ct) =>
        {
            var reservation = await reservations.RequestAsync(me.RequireId(), toolId, r.StartDate, r.EndDate, ct);
            return Results.Created($"/api/reservations/{reservation.Id}", reservation);
        });

        // The caller as Borrower.
        g.MapGet("/reservations/mine", (CurrentUser me, IReservationManager reservations, CancellationToken ct)
            => reservations.ListForBorrowerAsync(me.RequireId(), ct));

        // The caller as Owner: requests on their Tools.
        g.MapGet("/reservations/incoming", async (CurrentUser me, IToolManager tools, IUserManager users, IReservationManager reservations, CancellationToken ct) =>
        {
            var myTools = await tools.ListByOwnerAsync(me.RequireId(), ct);
            var names = (await users.ListAsync(ct)).ToDictionary(u => u.Id, u => u.Name);
            var incoming = new List<IncomingReservation>();
            foreach (var tool in myTools)
                foreach (var r in await reservations.ListForToolAsync(tool.Id, ct))
                    incoming.Add(new IncomingReservation(r, tool.Name, names.GetValueOrDefault(r.BorrowerId, "Unknown")));
            return incoming.OrderBy(i => i.Reservation.StartDate).ToList();
        });

        g.MapPost("/reservations/{id:guid}/accept", (Guid id, CurrentUser me, IReservationManager reservations, CancellationToken ct)
            => reservations.AcceptAsync(me.RequireId(), id, ct));

        g.MapPost("/reservations/{id:guid}/decline", (Guid id, CurrentUser me, IReservationManager reservations, CancellationToken ct)
            => reservations.DeclineAsync(me.RequireId(), id, ct));

        g.MapPost("/reservations/{id:guid}/cancel", (Guid id, CurrentUser me, IReservationManager reservations, CancellationToken ct)
            => reservations.CancelAsync(me.RequireId(), id, ct));
    }

    /// <summary>Demo-only controls for the simulated date. Mapped only when demo mode is enabled.</summary>
    public static IEndpointRouteBuilder MapDemoClock(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/demo/clock").WithTags("Demo clock");

        g.MapGet("/", (DemoTimeProvider clock) => Status(clock));

        g.MapPost("/", (SetDemoClockRequest r, DemoTimeProvider clock) =>
        {
            if (r.Date is null == r.AdvanceDays is null)
                return Results.BadRequest("Provide exactly one of Date or AdvanceDays.");
            if (r.Date is { } date) clock.SetToday(date);
            else clock.Advance(r.AdvanceDays!.Value);
            return Results.Ok(Status(clock));
        });

        g.MapDelete("/", (DemoTimeProvider clock) =>
        {
            clock.Reset();
            return Status(clock);
        });

        return app;
    }

    private static DemoClockStatus Status(DemoTimeProvider clock)
        => new(DateOnly.FromDateTime(clock.GetLocalNow().DateTime), clock.IsSimulated, clock.OffsetDays);
}

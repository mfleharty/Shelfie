using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.API;

/// <summary>
/// Loads a small demo data set so the site is not empty. Runs through the Managers, so the data
/// obeys the same rules as real use. Dates are relative to "today" on the (possibly simulated) clock.
/// Does nothing if any User already exists.
/// </summary>
public static class DemoSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserManager>();
        var tools = scope.ServiceProvider.GetRequiredService<IToolManager>();
        var windows = scope.ServiceProvider.GetRequiredService<IAvailabilityManager>();
        var reservations = scope.ServiceProvider.GetRequiredService<IReservationManager>();
        var clock = scope.ServiceProvider.GetRequiredService<TimeProvider>();

        if ((await users.ListAsync(ct)).Count > 0) return;

        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        DateOnly Day(int offset) => today.AddDays(offset);

        // Four Users around Lincoln, Nebraska. Omaha is just over 50 miles from Lincoln, so Dan and Olive
        // cannot see each other's Tools, but Dan and Ben (Waverly) can.
        var olive = await users.RegisterAsync("Olive Park", "olive@example.com", "12 O St, Lincoln NE 68502", ct);
        var ben = await users.RegisterAsync("Ben Ortiz", "ben@example.com", "4 Main St, Waverly NE 68462", ct);
        var cara = await users.RegisterAsync("Cara Nguyen", "cara@example.com", "88 Court St, Beatrice NE 68310", ct);
        var dan = await users.RegisterAsync("Dan Whitfield", "dan@example.com", "301 Farnam St, Omaha NE 68102", ct);

        var drill = await tools.AddAsync(olive.Id, "Cordless Drill", "18V drill with two batteries.", Category.PowerTools, null, ct);
        var trimmer = await tools.AddAsync(olive.Id, "Hedge Trimmer", "Electric, 22-inch blade.", Category.Garden, null, ct);
        var mixer = await tools.AddAsync(olive.Id, "Stand Mixer", "5-quart, with dough hook.", Category.Kitchen, null, ct);

        var saw = await tools.AddAsync(ben.Id, "Circular Saw", "7-1/4 inch corded saw.", Category.PowerTools, null, ct);
        var aerator = await tools.AddAsync(ben.Id, "Lawn Aerator", "Manual core aerator.", Category.Garden, null, ct);

        var cooker = await tools.AddAsync(cara.Id, "Pressure Cooker", "8-quart electric pressure cooker.", Category.Kitchen, null, ct);
        var tiller = await tools.AddAsync(cara.Id, "Rototiller", "Gas-powered, front tine.", Category.Garden, null, ct);

        var sander = await tools.AddAsync(dan.Id, "Orbital Sander", "5-inch random orbital sander.", Category.PowerTools, null, ct);
        var processor = await tools.AddAsync(dan.Id, "Food Processor", "12-cup food processor.", Category.Kitchen, null, ct);

        await windows.PublishAsync(olive.Id, drill.Id, Day(1), Day(21), ct);
        await windows.PublishAsync(olive.Id, trimmer.Id, Day(1), Day(10), ct);
        await windows.PublishAsync(olive.Id, trimmer.Id, Day(14), Day(28), ct); // two Windows for one Tool
        await windows.PublishAsync(olive.Id, mixer.Id, Day(1), Day(14), ct);
        await windows.PublishAsync(ben.Id, saw.Id, Day(2), Day(20), ct);
        await windows.PublishAsync(ben.Id, aerator.Id, Day(3), Day(12), ct);
        await windows.PublishAsync(cara.Id, cooker.Id, Day(1), Day(30), ct);
        await windows.PublishAsync(cara.Id, tiller.Id, Day(5), Day(15), ct);
        await windows.PublishAsync(dan.Id, sander.Id, Day(1), Day(25), ct);
        await windows.PublishAsync(dan.Id, processor.Id, Day(2), Day(9), ct);

        // One Accepted and two Pending Reservations, so the demo starts with something to act on.
        var held = await reservations.RequestAsync(ben.Id, drill.Id, Day(3), Day(5), ct);
        await reservations.AcceptAsync(olive.Id, held.Id, ct);
        await reservations.RequestAsync(cara.Id, mixer.Id, Day(2), Day(4), ct);
        await reservations.RequestAsync(dan.Id, saw.Id, Day(6), Day(8), ct);
    }
}

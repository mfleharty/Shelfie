using Shelfie.Contracts.Models;

namespace Shelfie.Managers.Tests.Fakes;

/// <summary>A fully wired set of Managers over in-memory Accessors, with today fixed at 2026-12-01.</summary>
internal sealed class World
{
    public TestClock Clock { get; } = new(new DateOnly(2026, 12, 1));
    public FakeGeocoder Geocoder { get; } = new();
    public UserManager Users { get; }
    public ToolManager Tools { get; }
    public AvailabilityManager Windows { get; }
    public ReservationManager Reservations { get; }
    public ToolPhotoManager Photos { get; }

    /// <summary>The stored Photos, so a test can see what no Manager returns, such as content left behind.</summary>
    public InMemoryToolPhotoAccessor StoredPhotos { get; } = new();

    public World()
    {
        var users = new InMemoryUserAccessor();
        var tools = new InMemoryToolAccessor();
        var windows = new InMemoryWindowAccessor();
        var reservations = new InMemoryReservationAccessor();
        var photos = StoredPhotos;

        Users = new UserManager(users, Geocoder);
        Tools = new ToolManager(users, tools, windows, reservations, photos, Clock);
        Photos = new ToolPhotoManager(tools, photos, Clock);
        Windows = new AvailabilityManager(tools, windows, reservations, Clock);
        Reservations = new ReservationManager(users, tools, windows, reservations, Clock);
    }

    public DateOnly Day(int offsetFromToday) => Clock.Today.AddDays(offsetFromToday);

    public Task<User> AddUserAsync(string name, string place = "Lincoln")
        => Users.RegisterAsync(name, $"{name.ToLowerInvariant()}@example.com", place);

    public Task<Tool> AddToolAsync(User owner, string name = "Drill")
        => Tools.AddAsync(owner.Id, name, "", Category.PowerTools, null);

    /// <summary>An Owner with one Tool that has one Window from tomorrow for 20 days.</summary>
    public async Task<(User Owner, Tool Tool, AvailabilityWindow Window)> OwnerWithToolAndWindowAsync(string place = "Lincoln")
    {
        var owner = await AddUserAsync("Olive", place);
        var tool = await AddToolAsync(owner);
        var window = await Windows.PublishAsync(owner.Id, tool.Id, Day(1), Day(20));
        return (owner, tool, window);
    }
}

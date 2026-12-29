using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers.Tests.Fakes;

internal sealed class InMemoryUserAccessor : IUserAccessor
{
    private readonly Dictionary<Guid, User> _items = [];
    public Task<User?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.GetValueOrDefault(id));
    public Task<IReadOnlyList<User>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<User>>(_items.Values.ToList());
    public Task SaveAsync(User user, CancellationToken ct = default) { _items[user.Id] = user; return Task.CompletedTask; }
}

internal sealed class InMemoryToolAccessor : IToolAccessor
{
    private readonly Dictionary<Guid, Tool> _items = [];
    private readonly HashSet<Guid> _removed = [];
    private IEnumerable<Tool> Current => _items.Values.Where(t => !_removed.Contains(t.Id));
    public Task<Tool?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(Current.FirstOrDefault(t => t.Id == id));
    public Task<IReadOnlyList<Tool>> ListAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<Tool>>(Current.ToList());
    public Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Tool>>(Current.Where(t => t.OwnerId == ownerId).ToList());
    public Task SaveAsync(Tool tool, CancellationToken ct = default) { _items[tool.Id] = tool; return Task.CompletedTask; }
    public Task RemoveAsync(Guid id, CancellationToken ct = default) { if (_items.ContainsKey(id)) _removed.Add(id); return Task.CompletedTask; }
}

internal sealed class InMemoryWindowAccessor : IAvailabilityWindowAccessor
{
    private readonly Dictionary<Guid, AvailabilityWindow> _items = [];
    public Task<AvailabilityWindow?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.GetValueOrDefault(id));
    public Task<IReadOnlyList<AvailabilityWindow>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<AvailabilityWindow>>(_items.Values.Where(w => w.ToolId == toolId).OrderBy(w => w.StartDate).ToList());
    public Task SaveAsync(AvailabilityWindow window, CancellationToken ct = default) { _items[window.Id] = window; return Task.CompletedTask; }
    public Task DeleteAsync(Guid id, CancellationToken ct = default) { _items.Remove(id); return Task.CompletedTask; }
}

internal sealed class InMemoryReservationAccessor : IReservationAccessor
{
    private readonly Dictionary<Guid, Reservation> _items = [];
    public Task<Reservation?> GetAsync(Guid id, CancellationToken ct = default) => Task.FromResult(_items.GetValueOrDefault(id));
    public Task<IReadOnlyList<Reservation>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Reservation>>(_items.Values.Where(r => r.ToolId == toolId).ToList());
    public Task<IReadOnlyList<Reservation>> ListByBorrowerAsync(Guid borrowerId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Reservation>>(_items.Values.Where(r => r.BorrowerId == borrowerId).ToList());
    public Task SaveAsync(Reservation reservation, CancellationToken ct = default) { _items[reservation.Id] = reservation; return Task.CompletedTask; }
    public Task SaveManyAsync(IReadOnlyList<Reservation> reservations, CancellationToken ct = default)
    {
        foreach (var r in reservations) _items[r.Id] = r;
        return Task.CompletedTask;
    }
}

/// <summary>Resolves a fixed set of place names, so tests control exactly where each User lives.</summary>
internal sealed class FakeGeocoder : IGeocoder
{
    public static readonly GeoLocation Lincoln = new(40.7894, -96.7086);
    public static readonly GeoLocation Waverly = new(40.9170, -96.5300);   // about 13 miles from Lincoln
    public static readonly GeoLocation Omaha = new(41.2565, -95.9345);     // about 52 miles from Lincoln

    private static readonly Dictionary<string, GeoLocation> Places = new()
    {
        ["Lincoln"] = Lincoln,
        ["Waverly"] = Waverly,
        ["Omaha"] = Omaha,
    };

    /// <summary>How many times a Residence has been geocoded.</summary>
    public int GeocodeCount { get; private set; }

    public Task<GeoLocation?> GeocodeAsync(string address, CancellationToken ct = default)
    {
        GeocodeCount++;
        return Task.FromResult(Places.TryGetValue(address.Trim(), out var loc) ? loc : (GeoLocation?)null);
    }
}

/// <summary>A clock tests can move. Uses UTC as local time so dates are predictable.</summary>
internal sealed class TestClock(DateOnly today) : TimeProvider
{
    private DateTimeOffset _now = new(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => _now;
    public void AdvanceDays(int days) => _now = _now.AddDays(days);
    public DateOnly Today => DateOnly.FromDateTime(_now.UtcDateTime);
}

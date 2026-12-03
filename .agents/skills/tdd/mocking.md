# When to Mock

Mock at **system boundaries** only:

- External APIs (geocoding, email, etc.)
- Databases (sometimes - prefer a throwaway SQLite file)
- Time/randomness
- File system (sometimes)

Don't mock:

- Your own classes/modules
- Internal collaborators
- Anything you control

In Shelfie the boundaries are the Accessor interfaces in `src/Contracts/Accessors`
and `TimeProvider`. Manager tests swap them for the in-memory fakes and the
test clock in `tests/Shelfie.Managers.Tests/Fakes`, and never mock a Manager.

## Designing for Mockability

At system boundaries, design interfaces that are easy to fake:

**1. Use dependency injection**

Pass external dependencies in rather than creating them internally:

```csharp
// Easy to fake
public sealed class UserManager(IUserAccessor users, IGeocoder geocoder) : IUserManager
{
    // geocoder.GeocodeAsync(address, ct) ...
}

// Hard to fake
public sealed class UserManager(IUserAccessor users) : IUserManager
{
    private readonly NominatimClient _geocoder = new(new HttpClient());
}
```

**2. Prefer SDK-style interfaces over generic fetchers**

Create a specific method for each external operation instead of one generic method with conditional logic:

```csharp
// GOOD: Each method is independently fakeable
public interface IReservationAccessor
{
    Task<Reservation?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> ListByToolAsync(Guid toolId, CancellationToken ct = default);
    Task SaveAsync(Reservation reservation, CancellationToken ct = default);
}

// BAD: Faking requires conditional logic inside the fake
public interface IStore
{
    Task<object?> QueryAsync(string table, string filter, CancellationToken ct = default);
}
```

The SDK approach means:
- Each fake returns one specific shape
- No conditional logic in test setup
- Easier to see which operations a test exercises
- Type safety per operation

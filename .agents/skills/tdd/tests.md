# Good and Bad Tests

Examples are C# with xUnit, in Shelfie's words. In this repo, Manager tests
arrange through `tests/Shelfie.Managers.Tests/Fakes/World.cs`.

## Good Tests

**Integration-style**: Test through real interfaces, not mocks of internal parts.

```csharp
// GOOD: Tests observable behavior
[Fact]
public async Task An_Owner_can_accept_a_Pending_Reservation()
{
    var w = new World();
    var (owner, tool, _) = await w.OwnerWithToolAndWindowAsync();
    var ben = await w.AddUserAsync("Ben");
    var request = await w.Reservations.RequestAsync(ben.Id, tool.Id, w.Day(3), w.Day(5));

    var accepted = await w.Reservations.AcceptAsync(owner.Id, request.Id);

    Assert.Equal(ReservationStatus.Accepted, accepted.Status);
}
```

Characteristics:

- Tests behavior users/callers care about
- Uses public API only
- Survives internal refactors
- Describes WHAT, not HOW
- One logical assertion per test

## Bad Tests

**Implementation-detail tests**: Coupled to internal structure.

```csharp
// BAD: Tests implementation details
[Fact]
public async Task AcceptAsync_calls_SaveAsync()
{
    var reservations = Substitute.For<IReservationAccessor>();
    var manager = new ReservationManager(users, tools, windows, reservations, clock);

    await manager.AcceptAsync(ownerId, reservationId);

    await reservations.Received(1).SaveAsync(Arg.Any<Reservation>(), Arg.Any<CancellationToken>());
}
```

Red flags:

- Mocking internal collaborators
- Testing private methods
- Asserting on call counts/order
- Test breaks when refactoring without behavior change
- Test name describes HOW not WHAT
- Verifying through external means instead of interface

```csharp
// BAD: Bypasses interface to verify
[Fact]
public async Task RegisterAsync_saves_to_database()
{
    await users.RegisterAsync("Alice", "alice@example.com", "Lincoln");
    var row = await db.Users.SingleAsync(u => u.Name == "Alice");
    Assert.NotNull(row);
}

// GOOD: Verifies through interface
[Fact]
public async Task A_registered_User_can_be_found_again()
{
    var alice = await users.RegisterAsync("Alice", "alice@example.com", "Lincoln");
    var found = await users.GetAsync(alice.Id);
    Assert.Equal("Alice", found?.Name);
}
```

**Tautological tests**: Expected value restates the implementation, so the test passes by construction.

```csharp
// BAD: Expected value is recomputed the way the code computes it
[Fact]
public void Ranges_that_share_a_day_overlap()
{
    var (a1, a2) = (new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3));
    var (b1, b2) = (new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 5));
    var expected = a1 <= b2 && b1 <= a2;
    Assert.Equal(expected, DateRange.Overlaps(a1, a2, b1, b2));
}

// GOOD: Expected value is an independent, known literal
[Fact]
public void Ranges_that_share_their_last_and_first_day_overlap()
{
    Assert.True(DateRange.Overlaps(
        new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3),
        new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 5)));
}
```

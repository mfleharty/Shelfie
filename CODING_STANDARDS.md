# Coding standards

The factory's implementer follows these, and its reviewer cites them by
heading. Each rule describes how Shelfie is already built. Use the words in
[GLOSSARY.md](GLOSSARY.md).

## Keep the layers in order

Each layer is its own project, and a project references only the layers below
it:

| Layer | Project | May reference |
| --- | --- | --- |
| Clients | `src/Clients/Shelfie.API`, `src/Clients/Shelfie.Web` | Managers (API only), Contracts |
| Managers | `src/Managers` | Engines, Accessors, Contracts |
| Engines | `src/Engines` | Accessors, Contracts |
| Accessors | `src/Accessors` | Contracts |
| Contracts | `src/Contracts` | nothing |
| Utilities | `src/Utilities` | nothing |

Shelfie.Web talks to Shelfie.API over HTTP, through `Services/ApiClient.cs`.
It never references Managers or Accessors. A new `ProjectReference` that
points up or sideways is a finding.

## Put behaviour in a Manager

A rule or use case lives in a Manager, behind its interface in
`src/Contracts/Managers`. An API endpoint reads the caller and the request,
calls one Manager method, and returns the result. A Blazor page calls
`ApiClient` and renders what comes back. Neither decides anything a Manager
should.

Move logic into an Engine in `src/Engines` only when a Manager grows too big,
or when two Managers need the same logic. `src/Utilities` is the last resort,
for code with no domain meaning.

## Talk to storage only through an Accessor

Only Accessors touch `ShelfieDbContext`, the geocoder, files or outside
services. Each Accessor implements an interface in `src/Contracts/Accessors`,
is `internal sealed`, and is registered in
`AccessorServiceCollectionExtensions`. Entities (`src/Accessors/Data/Entities.cs`)
stay `internal` and convert to and from the Contracts models with `ToModel`
and `FromModel`. A model in `src/Contracts/Models` never carries an EF Core
attribute.

## Changing an entity means deleting the local database

Shelfie creates its database with `EnsureCreated`, not migrations. After any
change to an entity or to `ShelfieDbContext`, say in the pull request that
`shelfie.db` must be deleted. Do not add EF Core migrations without a ticket
that asks for them.

## Fail with a Shelfie exception, not a return value

When a request breaks a rule, throw the matching type from
`src/Contracts/Exceptions`: `NotFoundException`, `ForbiddenException` or
`RuleViolationException`. The API maps each to an HTTP status in
`ErrorHandling.cs`. Write the message for the user, in the glossary's words.
Do not return `null`, `false` or an error code for a broken rule, and do not
catch these exceptions in an endpoint.

## Check who is acting in the Manager

The API reads the caller with `CurrentUser.RequireId()` and passes the id to
the Manager. The Manager checks that this User may act, for example that they
are the Tool's Owner, and throws `ForbiddenException` if not. An endpoint
never skips the check because the page hides a button.

## Inject the clock

Read today's date from the injected `TimeProvider`. Never call
`DateTime.Now`, `DateTime.UtcNow` or `DateOnly.FromDateTime(DateTime.Now)`.
The demo clock and the tests both depend on it.

## Days are DateOnly, and ranges include both ends

Availability Windows and Reservations are whole days. Use `DateOnly`, and
treat a range as including its start and end day. Use `DateRange` in
`src/Managers` for overlap and containment, rather than writing the
comparison again.

## Models are immutable records

Types in `src/Contracts/Models` and `src/Contracts/Requests` are `sealed
record`s. Change one with `with { ... }`, as `ReservationManager` does with a
status. Collections cross a boundary as `IReadOnlyList<T>`.

## Pass the CancellationToken through

Every async method that does I/O takes `CancellationToken ct = default` as its
last parameter and passes it to every call it makes. Async methods end in
`Async`.

## Test Managers through the World, and storage through SQLite

- Manager tests go in `tests/Shelfie.Managers.Tests`. Arrange them through
  `Fakes/World.cs` and its in-memory Accessors, the same way a User would
  reach the state. Do not mock a Manager's own collaborators one call at a
  time.
- Accessor tests go in `tests/Shelfie.Accessors.Tests` and inherit
  `AccessorTestBase`, which gives each class a throwaway SQLite file.
- API tests go in `tests/Shelfie.API.Tests` and use `ApiFactory`.
- Name a test as a sentence about the behaviour, in the glossary's words, for
  example `A_Borrower_cannot_reserve_their_own_Tool`.

## Keep files under 5000 tokens

The pre-commit hook rejects a file over about 20 KB, because an agent cannot
read and edit it in one go. Split it along its seams; the hook's message says
how. Vendored files under `wwwroot/lib` are exempt.

## A comment explains why

Write a comment only when the code cannot say why it is the way it is. Public
types and members in `src/Contracts` get a one-line `<summary>`.

# Shelfie

A proof-of-concept site where people lend their tools to, and borrow tools from, other people within 50 miles. It is a demo vehicle for building a software factory, not a hardened product. See [GLOSSARY.md](GLOSSARY.md) for the domain language.

## Run it

You need the .NET 10 SDK (pinned in `global.json`).

```
dotnet run --project src/Clients/Shelfie.API   # API on http://localhost:5031 (Swagger at /swagger)
dotnet run --project src/Clients/Shelfie.Web   # site on http://localhost:5270
```

Start the API first. In Development it creates `shelfie.db` (SQLite) next to the API and loads demo data: four Users around Lincoln, Nebraska, nine Tools, and a few Reservations. Delete `shelfie.db` to start over.

Demo notes:
- **Login is fake.** Pick a user on the home page. There is no password. The API reads the User id from the `X-Shelfie-User` header.
- **Demo clock.** The top bar of the site has "+1 day", "+7 days" and "Reset" buttons that simulate a different date. The API exposes it at `/api/demo/clock` in Development, or when `Demo:Enabled` is true.
- **Radius.** Dan (Omaha) is just over 50 miles from Olive (Lincoln), so they cannot see each other's Tools.
- **Geocoding is a stub by default.** It knows a handful of Nebraska and Kansas City postal codes. Include one in an address, for example `12 O St, Lincoln NE 68502`. To resolve real addresses with OpenStreetMap's Nominatim instead, set `Geocoding:Provider` to `Nominatim` (for example `Geocoding__Provider=Nominatim`). Shelfie then sends at most one request per second, with the User-Agent in `Geocoding:Nominatim:UserAgent`, and only when a Residence is registered or changed. `Geocoding:Nominatim:BaseUrl` points it at another Nominatim server. The demo data uses the stub's postal codes, so seed it with the stub.

Run the tests with `dotnet test Shelfie.sln`.

## Structure
- `src/Clients` - `Shelfie.API` (the backend) and `Shelfie.Web` (the Blazor site)
- `src/Managers` - classes and logic that execute the work
- `src/Engines` - extra logic only when managers get heavy or code is shared by managers
- `src/Accessors` - databases, API calls, file access
- `src/Contracts` - contracts used throughout the project
- `src/Utilities` - cross-cutting logic (last resort)
- `tests` - unit and API tests

## What is built and what is planned
The core is built: Users with a fake login, Residences and the Radius, Tools with a Category, Availability Windows, and Reservations (request, accept, decline) with a per-Tool calendar.

Planned features are tracked as GitHub issues labelled `backlog`: cancelling a Reservation, auto-declining competing requests, Messages, the Inbox, a Note on a request, and Category filtering and search.

## Software factory
Agents can build and review issues from GitHub labels. See [docs/agents/software-factory.md](docs/agents/software-factory.md). The rules they follow are in [CODING_STANDARDS.md](CODING_STANDARDS.md) and [CLAUDE.md](CLAUDE.md). The factory's tooling needs Node 22 or later: run `npm install` once, which also installs the pre-commit hook.

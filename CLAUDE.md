Shelfie is a .NET 10 app: an API (`src/Clients/Shelfie.API`) and a Blazor
site (`src/Clients/Shelfie.Web`). The Node tooling at the root (`package.json`,
`.sandcastle/`, `.husky/`) exists only for the software factory. See
[readme.md](./readme.md) for how to run it.

## Verification checks

Run these, in this order, before you report a change as complete:

1. `dotnet build Shelfie.sln`
2. `dotnet test Shelfie.sln`

`npm run check` runs both. If you changed `.sandcastle/agent-workflows/`, also
run `npm run typecheck:factory`.

The pre-commit hook builds the solution when a commit touches C#, Razor or
project files, and checks that no file is over 5000 tokens. Never skip it with
`--no-verify`.

## Rules

- [CODING_STANDARDS.md](./CODING_STANDARDS.md): where code goes and how it is
  written. Read it before you change `src/` or `tests/`.
- [GLOSSARY.md](./GLOSSARY.md): the domain words. Use them in code, tests,
  messages and issues, and avoid the words it lists under _Avoid_.

## When something breaks

| Symptom | Cause |
| --- | --- |
| `A compatible .NET SDK was not found` | `global.json` pins SDK 10.0.404 or a later 10.0.4xx. Install it from https://dotnet.microsoft.com/download/dotnet/10.0. |
| The API fails on startup after an entity changed | The database is made with `EnsureCreated`, which never updates an existing file. Delete `shelfie.db` next to the API. |
| The API answers 401 | No `X-Shelfie-User` header. Pick a User on the site's home page. |

## Agent skills

### Issue tracker

Issues and specs live as GitHub issues on `mfleharty/Shelfie`, managed with
the `gh` CLI. See `docs/agents/issue-tracker.md`.

### The software factory

Four GitHub workflows run agents on issues and pull requests when a label is
added: `agent:explore`, `agent:implement`, `agent:implement-spec` and
`agent:review`. See `docs/agents/software-factory.md`.

# Shelfie

## Structure
- `src/Clients` - websites, APIs, background workers
- `src/Managers` - classes and logic that execute the work
- `src/Engines` - extra logic only when managers get heavy or code is shared by managers
- `src/Accessors` - databases, API calls, file access
- `src/Contracts` - contracts used throughout the project
- `src/Utilities` - cross-cutting logic (last resort)
- `tests` - unit test project

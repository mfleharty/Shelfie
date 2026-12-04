// Fails when a file is too big for an agent to read and edit in one go.
// Tokens are estimated as bytes / 4, which is close enough for code.
// Usage: node scripts/check-file-tokens.js <file>...

import { readFileSync } from "node:fs";

const MAX_TOKENS = 5000;
const BYTES_PER_TOKEN = 4;

// Generated and vendored files that nobody edits by hand, and workflow files,
// which GitHub reads as one file each and which cannot be split.
const IGNORED = [
  /(^|\/)package-lock\.json$/,
  /(^|\/)wwwroot\/lib\//,
  /(^|\/)Migrations\//,
  /^\.github\/workflows\/[^/]+\.yml$/,
];

const isBinary = (contents) => contents.subarray(0, 8000).includes(0);

// lint-staged passes absolute paths. On Windows, cwd has backslashes, so
// normalise both before stripping it, or the anchored patterns never match.
const root = `${process.cwd().replaceAll("\\", "/")}/`;

const oversized = process.argv
  .slice(2)
  .map((file) => file.replaceAll("\\", "/").replace(root, ""))
  .filter((file) => !IGNORED.some((pattern) => pattern.test(file)))
  .map((file) => ({ file, contents: readFileSync(file) }))
  .filter(({ contents }) => !isBinary(contents))
  .map(({ file, contents }) => ({
    file,
    tokens: Math.ceil(contents.length / BYTES_PER_TOKEN),
  }))
  .filter(({ tokens }) => tokens > MAX_TOKENS);

if (oversized.length > 0) {
  console.error(`These files are over ${MAX_TOKENS} tokens (bytes / 4):\n`);
  for (const { file, tokens } of oversized) {
    console.error(`  ${file}: ~${tokens} tokens`);
  }
  console.error(`
Split each file before you commit. Do not delete code or squash it onto fewer
lines to get under the limit.

How to split:
- Find the seams. Look for groups of methods, components, or tests that
  change together and share little with the rest of the file.
- API endpoints (src/Clients/Shelfie.API/Endpoints): keep each endpoint a thin
  call into a Manager. Split the mapping into one file per group, for example
  ToolEndpoints.cs and ReservationEndpoints.cs.
- Razor pages (src/Clients/Shelfie.Web/Components): move a section of the
  page into its own component under Components/Shared, and move code out of
  the @code block into a class.
- Managers (src/Managers): split a Manager by use case, or move logic that
  several Managers share into an Engine (src/Engines). See CODING_STANDARDS.md.
- Tests: split by the behaviour under test, one file per area (for example
  ReservationManagerAcceptTests.cs, ReservationManagerDeclineTests.cs). Shared
  setup belongs in the test project's Fakes folder.
- Seed data: move large data literals into their own files.

When you are done, run \`npm run check\` and commit again.`);
  process.exit(1);
}

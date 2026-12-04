#!/bin/sh
# Runs every pre-commit check in parallel, and prints the log of each one that
# failed. The factory's agents commit through this hook, so it is the gate
# that keeps a broken build out of their pull requests.
#
# - lint-staged: scripts/check-file-tokens.js on the staged files.
# - build: `dotnet build Shelfie.sln`, which also compiles the tests. It runs
#   only when the commit stages a file the build reads, so a docs-only commit
#   stays fast. Tests stay in `npm run check` (`dotnet test`): the agents are
#   told to run them, and they would make every commit slow.
#
# lint-staged runs with --no-stash: its checks never write, and stashing would
# change the working tree under the checks running beside it.

logs=$(mktemp -d)
trap 'rm -rf "$logs"' EXIT

run() {
  name=$1
  shift
  ("$@" >"$logs/$name.log" 2>&1 || touch "$logs/$name.failed") &
}

run lint-staged npx lint-staged --no-stash --no-hide-partially-staged
if git diff --cached --name-only --diff-filter=ACMRD |
  grep -qiE '(\.(cs|razor|cshtml|csproj|props|targets|sln)|(^|/)global\.json)$'; then
  run build dotnet build Shelfie.sln --nologo -v q -clp:ErrorsOnly
fi
wait

status=0
for failed in "$logs"/*.failed; do
  [ -e "$failed" ] || continue
  name=$(basename "$failed" .failed)
  echo "✖ $name failed:"
  cat "$logs/$name.log"
  echo
  status=1
done
exit $status

# The software factory

Four GitHub workflows hand issues and pull requests to Claude. Each starts
when you add a label, and each one's header comment explains it in full.

| Label | On | What happens |
| --- | --- | --- |
| `agent:explore` | issues | A read-only run checks each labelled issue against the code, closes duplicates, and comments with its findings. |
| `agent:implement` | an issue | Builds the ticket on a new branch and opens a draft pull request. |
| `agent:implement-spec` | a spec issue | Cuts the spec into a queue of tickets, then builds them one at a time, in dependency order. |
| `agent:review` | a pull request | Reviews the pull request against `CODING_STANDARDS.md` and its issue, fixes what it can, and comments on the rest. |

A typical run: write an issue, add `agent:explore`, read its comment, then add
`agent:implement`. When the draft pull request opens, add `agent:review`.
Merging is always yours.

## How it is built

- `.github/workflows/agent-*.yml`: the workflows. They install .NET (from
  `global.json`) and Node, then run a script.
- `.sandcastle/agent-workflows/`: the scripts each workflow runs, written in
  TypeScript on [Sandcastle](https://www.npmjs.com/package/@ai-hero/sandcastle),
  with the prompt next to each script. `shared/common.ts` picks the model.
- `.agents/skills/`: the skills the agents use, for example `code-review` and
  `tdd`. `.claude/skills` is a link to this folder.
- `.husky/pre-commit` and `scripts/pre-commit.sh`: the hook every agent commit
  goes through. The workflows stop if it is not installed.

The agents follow `CLAUDE.md`, `CODING_STANDARDS.md` and `GLOSSARY.md`, so
change those to change how they work.

## One-time setup

1. Add two repository secrets (Settings → Secrets and variables → Actions):
   - `CLAUDE_CODE_OAUTH_TOKEN`: run `claude setup-token` to get one.
   - `FACTORY_PAT`: a fine-grained personal access token for this repository,
     with Issues, Pull requests, Contents, Workflows and Actions, all
     read/write.
2. Create the labels. No workflow can create the label that starts it.

   ```bash
   gh label create "agent:explore"        --color 5319E7 --description "The factory explores this ticket"
   gh label create "agent:implement"      --color 5319E7 --description "Hand this issue to the implementer agent"
   gh label create "agent:implement-spec" --color 5319E7 --description "Work this spec through the implement-spec queue"
   gh label create "agent:review"         --color 5319E7 --description "Ask the review workflow to read this pull request"
   ```

GitHub runs a label-triggered workflow from the copy on `main`, so the factory
starts working once these files are merged.

## Not set up yet

- Screenshots. The workflows can attach PNGs from `/tmp/evidence/` to a pull
  request, but nothing installs a browser, so the prompts do not ask for any.
- Mutation testing. The course used Stryker for JavaScript. Stryker.NET would
  be the .NET equivalent.

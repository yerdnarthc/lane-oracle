## Agent skills

### Issue tracker

Issues and specs for this repo live as GitHub issues (`yerdnarthc/lane-oracle`, via `gh issue view <n> --json ...` or the `github` MCP `issue_read` tool; avoid bare `--comments` off a TTY). See `docs/agents/issue-tracker.md`.

### Triage labels

Uses the five canonical triage labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context layout (`GLOSSARY.md` and `docs/adr/` at the repo root). See `docs/agents/domain.md`.

### Design system

UI changes in `src/LaneOracle.Web/**` follow `DESIGN.md` (Gruvbox Dark tokens, motion rules, and component invariants).

## Cloud ↔ Local Agent Workflow

### Roles & Branch Discipline

- **Cloud agents (planning, research, reviews):** Only create GitHub Issues, open/review PRs, or commit staged specs/files to `ai/staging`. Never push directly to `main`.
- **Local execution agents (any IDE/CLI agent):** Work on a dedicated feature branch off `main` (one branch per GitHub Issue). Pull specs or staged reference files from the target GitHub Issue or `origin/ai/staging`, integrate locally, and run the pre-PR checks from `.github/workflows/application-ci.yml` (`npm run verify:dotnet`, `npm run typecheck`, `npm run format:check`, and `npm run test:e2e`) when applicable before opening a PR.
- **Docs CI gate:** Any Markdown under `docs/**/*.md` must use plain, direct technical prose to pass `.github/workflows/avoid-ai-writing.yml`.
- **File discovery:** Filter globs under `src/`, `tests/`, and `tools/` by source extensions (e.g., `*.{cs,razor,ts}`) so `bin/` and `obj/` build outputs do not flood search results.

### Cross-Agent Handoff (When Switching Tools Mid-Ticket)

- **Before starting:** Check `git status`, `git branch --show-current`, and `git log -n 5 --oneline` to resume any in-progress work instead of restarting from scratch.
- **Before stopping or switching agents:** Leave the working tree clean with a `wip:` commit on the active feature branch (or a brief progress comment on the GitHub Issue) noting what is done, what failed, and the next concrete step.
- **Uncommitted scratch files:** Keep generated Repomix bundles and advisor briefs inside `.ai/context/` (gitignored) so they stay accessible across tools without polluting commits.

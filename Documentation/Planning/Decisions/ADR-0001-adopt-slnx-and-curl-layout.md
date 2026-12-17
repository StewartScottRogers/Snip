# ADR-0001 — Adopt the `.slnx` solution format and Curl's repository layout

- **Status:** Accepted
- **Date:** 2026-12-16
- **Decided by:** Stewart (set it up like Curl), detail decided by Claude under Stewart's delegation

## Context

Snip starts as a new repository. Its owner already runs Curl (a C# port of curl) and Surl with a
dark factory of parallel Claude Code lanes, and asked for Snip to be set up the same way, with the
same GitHub tooling.

## Decision

- One solution, `Snip.slnx`, in the XML `.slnx` format, which merges cleanly.
- Curl's layout: every project sits at the path of its solution folder with its full name as its own
  folder; no `src/` or `tests/`. Libraries are `Snip.<Area>.UnitLibrary` with `Snip.<Area>.UnitTests`
  beside them. Documentation, Tasks, Audit, Gap and `.claude` are shared projects with no build output.
- Curl's tooling: `.claude/`, `DarkFactory/`, the task board, the audit and gap offices, and the
  GitHub workflows, adapted from Curl rather than rewritten.
- Project names start with `Snip.`; package IDs start with `Snippy.`, as Curl's projects ship as `Surly.*`.

## Consequences

Good: the factory, board and CI behave as they do in Curl from the first day, and lessons learnt
there carry over. Bad: tooling adapted in bulk may still hold curl-specific assumptions; the audit
office is expected to find and file them.

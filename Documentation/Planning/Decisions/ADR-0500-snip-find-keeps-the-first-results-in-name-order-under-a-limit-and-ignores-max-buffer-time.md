# ADR-0500 â€” snip find keeps the first results in name order under a limit, and only checks --max-buffer-time

- **Status:** Accepted
- **Date:** 2026-12-27
- **Decided by:** Claude under Stewart's delegation (BL-931)

## Context

fd searches with several threads, holds results back for `--max-buffer-time` (100 ms) to sort them and then prints them as they come.
Which results `--max-results` keeps therefore changes from run to run. `snip find` walks on one thread in name order and prints each
result as it finds it.

## Decision

- **A limit keeps the first results in name order**, one of the answers fd can give, and the same one each time.
- **The walk stops at the limit** (`WalkAction.Stop`), and no further search path is walked. `-q` is a limit of 1 that prints nothing.
- **`--max-buffer-time` is checked as fd checks it and then not used**: nothing is held back.

## Consequences

Good: a limited search is repeatable and ends early. Bad: with several matches, the ones shown may differ from those a run of fd shows.

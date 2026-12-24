# ADR-0395: A difference becomes a task only when it matters to somebody who uses Snip

- Status: Accepted
- Date: 2026-12-24
- Decided by Stewart, on Claude's proposal

## Context

The board grew however much was finished. From 22 to 24 December 442 tasks were filed and 295 finished, and 305 were open: 209 deferred,
91 in Backlog and 5 in hand. At least 70 of the 83 filed on 24 December came out of other tasks, about 4 from the cookbook Snippy. Each
task compared Snip with its upstream in thousands of cases and filed every difference it left, however rare, because nothing said when a
difference is too small to track. The same search also found real faults, so it is worth keeping.

## Decision

- A finding becomes a task only for security, lost data, a crash, a hang, a wrong result in ordinary use, or what a user reports.
- What is small and in the code a task changes anyway is fixed on the spot, under the same gates.
- Everything else is one line in `KnownDifferences.txt` and no task.
- The whole rule is in `.claude/skills/task-board/SKILL.md`, "What becomes a task". The open tasks are sorted by it once.

Comparing in bulk stays as it is, and so do the quality gates. Matching the upstream stays the aim (ADR-0002).

## Consequences

Good: the board holds what matters, and shrinks when work is done. Bad: Snip knowingly differs from its upstreams in rare cases, which
only the list tells.

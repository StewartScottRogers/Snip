---
id: BL-794
title: Compare snip disk's database with gdu's after deleting in the terminal UI, in an Integration test
priority: Low
assignee: Claude
pipeline: direct
depends-on: [BL-581]
touches: [Conformance/Gdu]
requirement: none
created: 2026-12-23
completed: 2026-12-27
---
# BL-794 — Compare snip disk's database with gdu's after deleting in the terminal UI, in an Integration test

## Goal

An Integration test has snip disk and the pinned gdu 6.0.0 delete and empty items in the terminal UI over the same database, and compares what the database then holds.

## Context

BL-581 compared this by hand, both ways round, and found the same rows but for their ids (ADR-0328). `GduScreens` turns deleting off on purpose, so this needs a runner of
its own that works only on a tree it made in a temporary directory.

## Acceptance criteria

- [x] An Integration test stores a scan with one program, deletes a directory and empties a file with `-r` in the other, and finds the same rows but for ids.
- [x] It runs both ways round, and touches nothing outside the temporary directory it makes.

## Notes

- Found while finishing BL-581.
- `GduDeletionDatabaseDifferentialTests` passed against the pinned gdu 6.0.0 on Windows; the pseudo-terminal runner is Windows only, so it does not run elsewhere. No difference found.
- The runner is `GduDeletingScreen`. It sends `d`, `e` and the answer "yes" only while `MarkedTemporaryTree` accepts the path the screen lists: exactly the tree of a
  temporary directory the test made and marked, with no link anywhere in it. It checks before the key and again before the answer. Tests of their own cover the refusals.
- The rows are read with the Storage library's SQLite reader, compiled into the test project from its sources.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority: revisit when no Normal or High task is ready.
- 2026-12-27: Deferred -> Backlog. Stewart asked on 2026-12-27 to keep the lanes fed from the deferred tasks
- 2026-12-27: Backlog -> Doing. Criteria at claim: 807a05ed 5fa296ef.
- 2026-12-27: Doing -> Done. An Integration test compares the rows both ways round with gdu 6.0.0 after deleting and emptying in the UI; no difference found.

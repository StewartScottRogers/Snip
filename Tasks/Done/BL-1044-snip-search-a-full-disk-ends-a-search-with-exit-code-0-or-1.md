---
id: BL-1044
title: snip search > a full disk ends a search with exit code 0 or 1 and no message
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1044 — snip search > a full disk ends a search with exit code 0 or 1 and no message

## Goal

With standard output on `/dev/full`, a `snip search` that has output to write ends as the pinned rg does, not quietly with exit code 0 or 1.

## Context

Found in BL-1043 on Linux. `HeldOutputStream` (`Original/Ripgrep/Snip.Ripgrep.UnitLibrary/Searching`) takes every `IOException` for a gone reader, `OutputWriteFailedException` (ADR-0598) included. `snip search a` in a folder exits 0 and says nothing, where rg names each file it could not write and exits 2; a large single file exits 1. rg itself is quiet for a small single file, `--files`, `-c` and `-q`: measure each before changing it.

## Acceptance criteria

- [x] With standard output on `/dev/full`, `snip search` over a folder and over a large file ends with exit code 2 and the words the pinned rg writes.

## Notes

- ADR-0599. Measured on Linux (amd64 container) against rg 16.0.0 with standard output on `/dev/full`: the probe's cases over a folder, one file, stdin, `--files`, `--type-list`, `--generate` and a broken pipe gave the same exit codes and lines as rg after the change.
- Measured, against the Context: `-c` and `--files` are not always quiet. On several threads `-c` names each file, and a long `--files` list says `rg: No space left on device`. Both fixed here, as was `--type-list`, which rg leaves quiet.
- Only noted in `KnownDifferences.txt` (one line): which later files are named on one thread.
- Also changed outside `touches`, with no other task in Doing: the ADR, its README row and `KnownDifferences.txt`.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: 5f54d9f5.
- 2026-12-31: Doing -> Done. snip search reports output it cannot write as rg 16.0.0 does, with exit code 2.

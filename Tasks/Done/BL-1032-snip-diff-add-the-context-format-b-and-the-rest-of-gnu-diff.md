---
id: BL-1032
title: snip diff: add the context format, -B and the rest of GNU diff's options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-1030]
touches: [Original/Diff, Conformance/Diff, README.md, Documentation/Planning/Decisions, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-30
completed: 2026-12-30
---
# BL-1032 — snip diff: add the context format, -B and the rest of GNU diff's options

## Goal

`snip diff` takes the options of GNU diff that BL-1030 left out, or ends with exit code 2 saying so.

## Context

Follows BL-1030 (ADR-0590, ADR-0592; never read diffutils source). Left: `-c`/`-C` first, then `-B`, `-I`, `-y`, `-p`/`-F`, `-e`, `-n`, `-d`, `-S`, `-t`, `-T`, `--no-dereference` (on Windows diff writes MSYS link targets), `--ignore-file-name-case`, `--from-file`, `--to-file`, `--color` and the format strings. `-l` starts a program and must ask `SideEffectGate`. Split if too big.

## Acceptance criteria

- [x] Differential tests match the pinned `diff` for each option added.
- [x] What is not ported ends with exit code 2 and says so.
- [x] The quality gates and fast tests pass.

## Notes

- Ported: `-c`, `-C`, `--context`, `-NUM`, `-e`, `-f`, `-n`, `-p`, `-F`, `-B`, `-I`, `-t`, `-T`, `--tabsize`, `--suppress-blank-empty`, `-d`, `--horizon-lines`, `--binary`, `-S`, `--from-file`, `--to-file`, `--ignore-file-name-case`, `--no-ignore-file-name-case` (ADR-0593).
- Left, each ending with exit code 2: BL-1033 (`-y`), BL-1034 (`--color`, formats), BL-1035 (`-l`, `--no-dereference` and the rest).
- Fixed on the way: `--unified=` showed 3 lines where diff shows none, and `-w` and `-i` could place a change differently because lines equal only when ignored were set aside with the common ends.
- `touches` widened for the README feature line, the ADR and two lines of known differences.

## Log

- 2026-12-30: Created.
- 2026-12-30: Backlog -> Doing. Criteria at claim: c6a286b7 a37f264a 792bd323.
- 2026-12-30: Doing -> Done. Added the context format, editor scripts, -B, -I, -p, -F, -t, -T, -S, --from-file, --to-file and the smaller options; differential tests match the pinned diff on Windows and Linux. Left to BL-1033, BL-1034 and BL-1035.

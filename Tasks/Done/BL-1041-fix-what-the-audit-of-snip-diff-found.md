---
id: BL-1041
title: Fix what the audit of snip diff found
priority: High
assignee: Claude
pipeline: direct
depends-on: []
touches: [Original/Diff, Conformance/Diff, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions, llms.txt, README.md, .github/site, .github/gource, .github/workflows/integration.yml]
requirement: none
created: 2026-12-31
completed: 2026-12-31
---
# BL-1041 — Fix what the audit of snip diff found

## Goal

Each finding of the audit of `snip diff` is fixed with a test, or recorded where it is deliberately kept.

## Context

BL-1038's three audits reported on 2026-12-31 (commit 83308beb22). Never read diffutils source (ADR-0590).

Security:
- S1 `--line-format=%` followed by many zeros parses in quadratic time (16,000 zeros 27 s; diff 0.09 s): `FormatParser.cs:22-26`.
- S2 A cancelled `-d` run through the .NET API keeps searching for minutes: `ShortestEditSearch.cs:84-99`, `LineComparison.cs:46`.
- S3 Opening an operand is outside `CancellableCalls.Call`, so a FIFO with no writer cannot be cancelled: `FileComparison.cs:305`, `DiffCommand.cs:195`.
- S4 (noted) The regex limit is per match, so `LinePattern.cs:9` 'no expression hangs the run' overstates.
Conformance, against the pinned diff:
- C1 `-x`/`-X` given before `--ignore-file-name-case` (or `--no-...`): diff applies the case rule in force when the pattern is read; snip applies the last one, so a file is silently left out. `-x b.txt --ignore-file-name-case D E`.
- C2 `-Z` in a UTF-8 locale differs for more than the recorded 'space then tab' (4 spaces against 2 tabs: diff says 1c1). Correct KnownDifferences.txt and SCOPE.md.
- C3 `--from-file=- a b` with stdin: diff ends `diff: -: Bad file descriptor`, exit 2 for b; snip reads stdin as empty. C4 `--to-file=- a b` with all the same: diff is silent, snip reports a deletion.
- C5 `-y`, no locale or C: byte 0xAD takes one column in diff and none in snip.
- C6 UTF-8 locale: usage errors quote with curly quotes in diff, straight in snip.
- C7 `diff a F` with folder `F/a`: diff says `F/a: Is a directory`, snip `Permission denied`; diff leaves `F/sp ace` unquoted.
- C8 `diff a/x b` and `diff a/ b` with file `a`: diff says `Not a directory`.
- C9 `-r -e --label L P Q`, two pairs lacking a final newline: diff repeats the message, snip writes it once.
- C10 Conflicting group formats with `-D`: diff names '%=', snip the other format.
Truthfulness:
- T1 `.github/site/download/index.html.template:8` says no subcommand is ported. T2 `llms.txt:3` understates diff. T3 `README.md:71` lists ported options as future.
- T4 The palette limit applies whenever `--color` is not `never` (SCOPE.md:97, KnownDifferences). T5 SCOPE.md says `-c` and `-y` are whole 'Yes' though time and width differences apply; KnownDifferences' time lines name only `-u`.
- T6 ADR-0591, 0592, 0593 'not ported' and 'CI does not compare' statements are stale: mark them superseded. ADR-0591:34 cost limit wording against `LineComparison.Compare`.
- T7 `integration.yml:21` says no upstream is installed on Windows. T8 `FileComparison.cs:155` clock comment. T9 `DiffAiHelp.cs:50` lacks 'unless -a'. T10 `.github/gource/site/index.html` says ten tools.

## Acceptance criteria

- [x] S1, S2, S3, C1 and C5 are fixed, each with a test that failed before.
- [x] C3, C4, C7 and C8 match the pinned diff or are one line in KnownDifferences.txt with the reason; so for C6, C9, C10.
- [x] C2, S4 and T1 to T10 are corrected.
- [x] Differential tests, fast tests and the quality gates of the changed libraries pass.

## Notes

- Fixed with a test that failed before: S1 (atomic flags in the format regex), S2 (cancellation looked at each step of the search),
  S3 (`DiffSession.Open` opens through `CancellableCalls.Call`), C1 (each `-x`/`-X` keeps the case rule in force where it stands),
  C5 (0xAD takes no column in the Windows build).
- Fixed to match the pinned diff: C3, C4 (standard input used again: a bad descriptor as the first file, the first file against
  itself as the second), C6, C7, C8, C9, C10. Differential tests in `DiffAuditDifferentialTests`, run on Windows and in a Linux
  container against the pinned diff.
- Recorded in KnownDifferences.txt: the corners of C3/C4 (`-` also an operand, or a comparison with `-` ending at a directory or
  an unopenable file), and on Windows an operand with a character no file name may hold (Input/output error), found on the way.
- C2 and S4 are corrected in the documents, not changed in code.

## Log

- 2026-12-31: Created.
- 2026-12-31: Backlog -> Doing. Criteria at claim: 4a6b8a89 d6b63121 d0bc9de2 9e789830.
- 2026-12-31: Doing -> Done. Every finding of the audit of snip diff is fixed with a test, or recorded in KnownDifferences.txt.

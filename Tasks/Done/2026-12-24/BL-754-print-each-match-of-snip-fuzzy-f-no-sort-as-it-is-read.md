---
id: BL-754
title: Print each match of snip fuzzy -f --no-sort as it is read
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-523]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary, Original/Fzf/Snip.Fzf.UnitTests/FzfFilterModeTests.cs, Original/Fzf/Snip.Fzf.Filter.UnitLibrary, Original/Fzf/Snip.Fzf.Filter.UnitTests, Original/Fzf/Snip.Fzf.Process.UnitLibrary, Original/Fzf/Snip.Fzf.Process.IntegrationTests/SystemProcessRunnerStreamedOutputTests.cs, Original/Fzf/Snip.Fzf.Source.UnitLibrary/CLAUDE.md, Conformance/Fzf/Snip.Conformance.Fzf.IntegrationTests/FzfStreamingFilterTests.cs, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Product/Upstreams/Fzf.md, Documentation/Planning/Decisions/ADR-0049-fzf-filter-ranks-by-the-backtraced-match-and-reads-whole-input.md, Documentation/Planning/Decisions/ADR-0425-snip-fuzzy-f-no-sort-prints-what-each-read-completes.md]
requirement: none
created: 2026-12-23
completed: 2026-12-24
---
# BL-754 — Print each match of snip fuzzy -f --no-sort as it is read

## Goal

`snip fuzzy -f QUERY --no-sort`, without `--tac` or `--sync`, prints each match as soon as its line has been read, as fzf does.

## Context

Found by BL-523. fzf 0.76.0 has a streaming filter for exactly these options (`streamingFilter` in `src/core.go`, MIT). Measured on Linux on
2026-12-23: with `--bind 'start:reload:echo x1; exec sleep 6'`, piped to a reader of one line, fzf gives `x1` at once and snip only after the
command has ended. So snip never prints anything for an input that never ends, and keeps all of it in memory. `FzfFilterMode` reads
everything first, standard input too (read in the code, not measured). `IFzfProcessRunner` can already hand on a command's output as it
arrives (`FzfOutputMode.Stream`).

## Acceptance criteria

- [x] A test in `FzfFilterModeTests` sees a match printed while standard input is still open, and one while the `start:reload` command still runs.
- [x] Without `--no-sort`, or with `--tac` or `--sync`, the output is what it was, and the fzf differential tests pass.
- [x] `Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary,Snip.Fzf.Filter.UnitLibrary` passes every gate.

## Notes

- `touches` was widened: a command whose output is no longer read made `SystemProcessRunner` wait for ever, also when cancelled, so it is
  fixed here with its own Integration tests. The rest is documents and the conformance test. No other task in Doing named these files,
  except the shared list `KnownDifferences.txt`.
- Decided in ADR-0425.
- Measured on 2026-12-24: every gate at 100% for `Snip.Fzf`, `Snip.Fzf.Filter` and `Snip.Fzf.Process`; the fzf conformance tests pass on Windows (82, 167
  skipped there as Unix only) and Linux (249), and the new streaming tests passed 6 times in a row on a Linux with every processor busy.

## Log

- 2026-12-23: Created.
- 2026-12-24: Backlog -> Doing. Criteria at claim: 561c0891 21458eb0 776eb715.
- 2026-12-24: Doing -> Done. Each match is printed as its line is read, as fzf does (ADR-0425).

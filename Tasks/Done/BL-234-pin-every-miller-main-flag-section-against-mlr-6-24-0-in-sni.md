---
id: BL-234
title: Pin every Miller main flag section against mlr 6.24.0 in Snip.Miller.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178, BL-233]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary/MillerColorFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerColorNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFileFormatFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFormatOnlyFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerInputHandlingFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerKeystrokeSaverFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerLegacyFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerMiscFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorFlags.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerSeparatorNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagTable.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagBuilder.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagInput.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlagResult.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerFlag.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerIntegerText.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerShortFlagSplitter.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerReaderOptions.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerWriterOptions.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerFlagTableTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerColorNamesTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerIntegerTextTests.cs, Original/Miller/Snip.Miller.Options.UnitTests/MillerShortFlagSplitterTests.cs]
requirement: none
created: 2026-12-17
completed: 2026-12-17
---
# BL-234 — Pin every Miller main flag section against mlr 6.24.0 in Snip.Miller.Options

## Goal

Every main flag in Miller.md's Options table parses as mlr 6.24.0 does, with its aliases and value syntax.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 (pkg/cli, pkg/climain) may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Start from the flag table files committed by BL-233 in Snip.Miller.Options. Miller.md's Options table lists every flag by section with its aliases, including the --X2Y keystroke-savers, -p, -T and the legacy no-op flags. Compare each section with the pinned binary and fix what differs.

## Acceptance criteria

- [x] Every flag in Miller.md's Options table is recognised with its aliases and value syntax, each section pinned by unit tests against mlr 6.24.0's behaviour.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary passes every gate.

## Notes

Split from BL-167.

- Measured against the pinned mlr 6.24.0 (`mlr help flags`, `help format-conversion-keystroke-saver-flags`,
  `help list-separator-aliases`, `--list-color-names`, and runs of each flag on a small CSV). Every name and
  alias group in all 15 sections matches the BL-233 table, as do all 144 `--X2Y` letter pairs (126 accepted,
  18 rejected: every `b2*`, `m2m`, `m2b`, `p2b`, `u2b`, `u2u`, `y2b`), the separator and colour names, the
  legacy no-ops (each takes no argument: `--vflatsep :` makes `:` the verb), the integer and colour value
  checks, and which flag the `--md-aligned` errors name (the canonical name: `-c` gives `--csv`). No
  production code differed, so this task only adds tests: `MillerFlagTableTests` now pins each section's
  names and aliases, that the table holds nothing else, every saver's formats and the rejected ones, the
  legacy, compressed-data, JSON-only and profiling flags, and the `--md-aligned` flag naming.
- Left to other tasks, as they are not the flag table: `--ofmt` format checks and `--tz` happen when
  records are written, `-i`/`-o` format names are checked when the reader and writer are made, and
  `--profile`/`-s` are handled in the parser's first pass (BL-235 pins the parser's errors).
  `mlr --cpuprofile` as the last argument panics in Go (exit 2); not pinned.
- The tests read no files and start no processes, so they are platform-neutral. Build clean, fast tests
  green, Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary: 0 failing members.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 50bf9dc9 8bc57e7a.
- 2026-12-17: Doing -> Done. Every Miller main flag section is pinned against mlr 6.24.0 by unit tests; the table matched, no fixes needed

---
id: BL-425
title: Port mlr 6.24.0's other help flags and topics to snip data
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-176, BL-617, BL-635]
touches: [Original/Miller/Snip.Miller.UnitLibrary/MillerHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerHelpTopics.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerRun.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerAiHelp.cs, Original/Miller/Snip.Miller.UnitLibrary/CLAUDE.md, Original/Miller/Snip.Miller.UnitLibrary/Snip.Miller.UnitLibrary.csproj, Original/Miller/Snip.Miller.UnitTests/MillerHelpTests.cs, Original/Miller/Snip.Miller.Help.UnitLibrary, Original/Miller/Snip.Miller.Help.UnitTests, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerColorNames.cs, Original/Miller/Snip.Miller.Options.UnitLibrary/MillerNamedColor.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerHelpDifferentialTests.cs, Original/Miller/Snip.Miller.UnitLibrary/MillerCommand.cs, Original/Miller/Snip.Miller.UnitTests/MillerCommandTests.cs, Documentation/Planning/Decisions/ADR-0192-snip-ends-a-command-when-the-reader-of-its-output-has-gone.md, Documentation/Planning/Decisions/ADR-0269-snip-data-prints-millers-lists-whole-and-stops-its-descriptions-at-the-first-unported-part.md, Snip.slnx]
requirement: none
created: 2026-12-18
completed: 2026-12-23
---
# BL-425 — Port mlr 6.24.0's other help flags and topics to snip data

## Goal

snip data -L, -f, -F, -k, -K, the colour lists, help topics and the other help terminals print mlr 6.24.0's bytes.

## Context

BL-176 ported --version, --bare-version, -h/--help, -l, version, help, help verb and verb --help. The rest answer 'snip data: mlr X is not yet ported from Miller.' with exit 2 (MillerHelp, ADR-0168). Measure each with the pinned mlr 6.24.0, using timeout and </dev/null (mlr -L waits on stdin otherwise). help verb on an unported verb prints the earlier usages and then exits 2: fold it in once the verb lands. Split this task if the function help (-f, -F, -k, -K) needs its own library.

## Acceptance criteria

- [x] snip data -L, -f, -F, -k, -K and help topics each give mlr 6.24.0's stdout and exit code, pinned by unit tests.

## Notes

- 2026-12-23: Split as the Context allows. `Snip.Miller.Help` holds the texts (ADR-0269). This slice ports -f, -F, -k, -K, both colour lists and the topics `topics`, `basic-examples`, `mlrrc`, `type-arithmetic-info` (and `-extended`), and every verb, function and keyword topic. The rest is BL-698 (main flags), BL-695 (search), BL-696 (JSON) and BL-697 (paragraphs, docgen topics).
- `touches` widened: the new library, its wiring in `Snip.Miller.UnitLibrary`, and `MillerColorNames`, which now holds each colour's code so the list is kept once.
- `help file-formats` prints mlr's text up to the first unported format, then exits 2; `-L` did so for verbs until BL-617 and BL-635 landed. Measured: mlr puts an empty line between two verbs in `-L` but not before its last separator, unlike `help verb`.
- 2026-12-23: `-L` is byte-identical to mlr on Windows and Linux (SHA-256 b4006145...). Each flag and `help topics` were compared alone, repeated, with extra words, after main flags and to a closed pipe. Off Windows help exited 0 on a closed pipe where mlr gives 141: `MillerCommand` now answers it, so `touches` has that file, its tests and ADR-0192. `help -L` and other name searches stay BL-695.

## Log

- 2026-12-18: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 5e73c001.
- 2026-12-23: Doing -> Blocked. Everything but -L is done: -L prints every verb's usage, so it stops with exit 2 until BL-635 (bar, histogram, sparkline) and BL-617 (bootstrap-ci) land, both in Deferred. Then only check -L against mlr and tick the criterion. Claude can clear it by porting them.
- 2026-12-23: Blocked -> Doing. Criteria at claim: 5e73c001.
- 2026-12-23: Doing -> Done. snip data -L, -f, -F, -k, -K and help topics give mlr 6.24.0's stdout, stderr and exit code on Windows and Linux, also to a closed pipe.

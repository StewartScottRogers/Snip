---
id: BL-167
title: Port Miller's main flags into Snip.Miller.Options
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-178]
touches: [Original/Miller/Snip.Miller.Options.UnitLibrary, Original/Miller/Snip.Miller.Options.UnitTests]
requirement: none
created: 2026-12-17
completed: 2026-12-24
---
# BL-167 — Port Miller's main flags into Snip.Miller.Options

## Goal

Snip.Miller.Options parses mlr 6.24.0's main flags, .mlrrc and the verb chain split on then into an options record, with Miller's exact error messages.

## Context

Miller is BSD-2-Clause (Documentation/Product/Upstreams/Miller.md, BL-027), so its Go source at tag v6.24.0 may be read and translated; the pinned mlr 6.24.0 binary decides the right answer (ADR-0002): measure before pinning output. BCL only. ADR-0075 lays out the parts. Translate pkg/cli (option_parse.go, option_types.go) and the command-line and .mlrrc parsing of pkg/climain. Miller.md's Options table lists every flag by section with its aliases, including the --X2Y keystroke-savers, -p, -T and the legacy no-op flags. .mlrrc: MLRRC (__none__ reads none), else HOME/.mlrrc then ./.mlrrc, one flag per line, leading -- optional; take the environment lookup and file reader as injected functions, never Environment or File directly, and do not change Snip.Command.Abstractions. Split the rest of the command line into verb segments on then, keeping each verb's arguments raw for its verb to parse; file names follow the last verb. Errors (Miller.md, Errors table): option "--x" not recognized, 'then' must have a verb after it; no arguments prints the usage on stderr. Reference Snip.Miller.Records only if a value type is needed.

## Acceptance criteria

- [x] The work was done elsewhere: BL-233 to BL-235, all in `Done`.

## Notes

Closed by BL-928 as already done elsewhere: BL-233 to BL-235.

The criteria before that, none of them ticked:

- Every flag in Miller.md's Options table is recognised with its aliases and value syntax, each section pinned by unit tests against mlr 6.24.0's behaviour.
- The verb chain is split on then into verb name and raw arguments plus trailing file names, and -n, --from, --mfrom, -s and --files are honoured.
- .mlrrc is read through injected seams as MLRRC, HOME and ./.mlrrc direct, each case unit tested.
- Each Options-level row of Miller.md's Errors table gives its exact message, pinned by a unit test.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Options.UnitLibrary passes every gate.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: 50bf9dc9 0ac36fca ee20ca55 78830d65 8bc57e7a.
- 2026-12-17: Doing -> Deferred. Too big for one run; split into BL-233, BL-234 and BL-235.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: 152ef698.
- 2026-12-24: Doing -> Done. No open work: done by BL-233 to BL-235 (ADR-0395, BL-928).

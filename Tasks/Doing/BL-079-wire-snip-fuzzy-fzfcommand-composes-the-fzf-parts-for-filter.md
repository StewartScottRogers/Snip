---
id: BL-079
title: Wire snip fuzzy: FzfCommand composes the fzf parts for filter mode
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-075, BL-076, BL-077, BL-078]
touches: [Original/Fzf/Snip.Fzf.UnitLibrary/FzfCommand.cs, Original/Fzf/Snip.Fzf.UnitLibrary/Snip.Fzf.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.UnitTests]
requirement: none
created: 2026-12-17
completed:
---
# BL-079 — Wire snip fuzzy: FzfCommand composes the fzf parts for filter mode

## Goal

snip fuzzy -f QUERY runs for real: FzfCommand composes Snip.Fzf.Options, Query, Algorithm and Filter and returns fzf 0.76.0's output and exit codes, replacing NotYetPorted.

## Context

Snip.Fzf.UnitLibrary is wiring only (its CLAUDE.md; Fd's FdCommand, BL-010, is the model). Map the parsed options to the Filter and Query settings, read FZF_DEFAULT_OPTS / FZF_DEFAULT_OPTS_FILE through the Options seams from the real environment at the edge, and report option errors on stderr with exit 2. Without -f/--filter fzf needs a terminal: until the interactive finder is ported, that mode answers through NotYetPorted.Report (exit 2), and --bash/--zsh/--fish/--nushell, --man and the interactive finder are filed as follow-up tasks. Measurements: Documentation/Product/Upstreams/Fzf.md.

## Acceptance criteria

- [ ] printf lines | snip fuzzy -f main prints what fzf 0.76.0 prints for the same input (Fzf.md's Filter mode table), with exit 0, and exit 1 when nothing matches.
- [ ] An option error prints fzf's message on stderr and exits 2; --version prints fzf's version line and --help fzf's help text as measured from the pinned binary.
- [ ] FzfCommand returns IsPorted true and an AiHelp listing the options snip fuzzy takes and its exit codes, so snip --ai-help shows them; running without -f still reports not yet ported.
- [ ] FzfCommand no longer calls NotYetPorted for filter mode; Snip.Fzf.UnitTests cover the wiring.
- [ ] Follow-up tasks are filed for the interactive finder, --man and the shell integration scripts.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Fzf.UnitLibrary passes every gate.

## Notes

- From BL-078 (ADR-0049): parse the --filter query with `FzfQuerySettings.WithPositions = true` before calling `FzfFilter.RunAsync`; fzf ranks by the backtraced match start, which Snip.Fzf.Query reports only with positions. Map --with-nth/--accept-nth templates (non-range expressions) here too.

## Log

- 2026-12-17: Created.
- 2026-12-17: Backlog -> Doing. Criteria at claim: b4082b09 ec76ef0b 65925752 d4d24eba 293a5564 a0de1409.

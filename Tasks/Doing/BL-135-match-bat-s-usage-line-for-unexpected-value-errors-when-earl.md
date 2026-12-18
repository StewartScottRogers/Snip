---
id: BL-135
title: Match bat's usage line for unexpected-value errors when earlier arguments came from BAT_OPTS or repeat the flag
priority: Normal
assignee: Claude
pipeline: direct
depends-on: [BL-113]
touches: [Original/Bat/Snip.Bat.Options.UnitLibrary/BatCommandLineParser.cs, Original/Bat/Snip.Bat.Options.UnitTests/BatOptionsParserTests.cs]
requirement: none
created: 2026-12-17
completed:
---
# BL-135 — Match bat's usage line for unexpected-value errors when earlier arguments came from BAT_OPTS or repeat the flag

## Goal

`snip view`'s option parser prints bat 0.27.0's exact usage line for "unexpected value ... no more were expected" errors in the cases ADR-0060 leaves out.

## Context

ADR-0060 and BL-113 model clap's usage line for `--flag=value` errors as: the visible arguments given, minus an option whose separate value is still pending, plus the failing flag. bat drops more than that in some cases, measured with the pinned bat.exe 0.27.0:

- `BAT_OPTS=-n bat -A --show-all=x` prints `Usage: bat.exe --show-all [FILE]...` (Snip prints `--number --show-all`).
- `bat -A -l rust --number=x` prints `--show-all --number`, which the model already matches; the open question is what rule drops `-n` above (an argument from BAT_OPTS, or the failing flag given earlier as `-A`).

Measure more cases with the pinned binary (`Get-UpstreamBinaries.ps1`) to find the rule before changing `BatCommandLineParser.RejectFlagValue`.

## Acceptance criteria

- [ ] `BAT_OPTS=-n bat -A --show-all=x` and at least three further measured cases are pinned by unit tests with bat's exact stderr bytes, and pass.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.Options.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-17: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: aef9bd75 cc71697e.

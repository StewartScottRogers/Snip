---
id: BL-293
title: Port snip view's pager: --paging=always and --pager
priority: Normal
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.UnitLibrary, Original/Bat/Snip.Bat.UnitTests, Original/Bat/Snip.Bat.Options.UnitLibrary, Original/Bat/Snip.Bat.Options.UnitTests, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests/BatPagerDifferentialTests.cs, Documentation/Product/Upstreams/Bat.md, Documentation/Planning/Decisions/ADR-0198-snip-view-starts-bat-s-pager-behind-a-seam-and-refuses-the-builtin-one-at-a-terminal.md, Documentation/Planning/Decisions/README.md]
requirement: none
created: 2026-12-18
completed: 2026-12-22
---
# BL-293 — Port snip view's pager: --paging=always and --pager

## Goal

snip view --paging=always pipes its output through the pager bat 0.27.0 would start (--pager, BAT_PAGER, PAGER, less with bat's LESS arguments), and -pp after it turns paging off, as bat does.

## Context

BL-111 (ADR-0134) answers --paging=always with "not yet ported" (BatSettings.RefuseWhatIsNotPorted). Translate src/output.rs and src/pager.rs at a1a7917 (bat is MIT, Bat.md). Starting a child process is real: put it behind a seam in Snip.Bat.UnitLibrary, unit-test the command line it builds with a fake, and keep the real start in an Integration test project (ADR-0008). Measure with the pinned bat.exe which pager and arguments it chooses for each of --pager, BAT_PAGER and PAGER.

## Acceptance criteria

- [x] The pager command line snip view builds for --pager, BAT_PAGER, PAGER and the default matches bat 0.27.0's, pinned by unit tests with a fake process seam.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Bat.UnitLibrary passes every gate.

## Notes

- Found in BL-292: bat pages --help even when piped (App::display_help, use_pager). Without less on PATH it writes "\e[33m[bat warning]\e[0m: Pager 'less' not found, outputting to stdout instead" to stderr; --paging=never or -P does not. snip view writes no warning, so BatDifferentialTests compares the coloured help with --paging=never.
- Touches widened (no other task in Doing names these): the options say whether `-p` came after `--paging`, the real pager start needs a differential test, and the decision and measurements need an ADR and Bat.md.
- Plan and measurements: ADR-0198 and Bat.md, "The pager". Follow-ups: BL-554 (builtin pager at a terminal), BL-555 (bat at a terminal), BL-556 (NO_COLOR and the message prefixes).

## Log

- 2026-12-18: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: 4d651ddf e2545c4f.
- 2026-12-22: Doing -> Done. snip view --paging=always and its help start the pager bat 0.27.0 starts, with the same arguments; 62 of 62 bat differential tests match

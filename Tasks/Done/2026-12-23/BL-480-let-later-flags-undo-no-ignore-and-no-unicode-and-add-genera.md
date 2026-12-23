---
id: BL-480
title: Let later flags undo --no-ignore and --no-unicode, and add --generate complete-nushell, in snip search
priority: Normal
assignee: Claude
pipeline: port
depends-on: [BL-066]
touches: [Original/Ripgrep/Snip.Ripgrep.Options.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.Options.UnitTests, Original/Ripgrep/Snip.Ripgrep.UnitLibrary, Original/Ripgrep/Snip.Ripgrep.UnitTests, Conformance/Ripgrep/Snip.Conformance.Ripgrep.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt]
requirement: none
created: 2026-12-22
completed: 2026-12-23
---
# BL-480 — Let later flags undo --no-ignore and --no-unicode, and add --generate complete-nushell, in snip search

## Goal

Three option differences from rg 16.0.0 found in BL-066 are closed.

## Context

Measured on rg 16.0.0:
- `--files --no-ignore --ignore-vcs` leaves out git-ignored files again; snip lists them, because RipgrepSettings.NoIgnore hides the flags after it.
- `--generate complete-nushell` prints a script; snip says the choice is unrecognized. The other texts are in Snip.Ripgrep.UnitLibrary/Assets/Generate.
- Check also `--no-unicode` with `--pcre2-unicode` and `--no-pcre2-unicode` with `--unicode`: snip keeps two settings and combines them with OR.

## Acceptance criteria

- [x] `--no-ignore` or `-u` followed by each `--ignore-*` flag selects rg 16.0.0's files in unit tests.
- [x] `--generate complete-nushell` prints the pinned binary's text.
- [x] The Unicode flags in either order behave as measured on rg 16.0.0, in unit tests.
- [x] The changed libraries meet the quality gates (Measure-CodeQuality.ps1).

## Notes

- In rg 16.0.0 `--no-ignore` and the first `-u` turn off five kinds at once (dot, exclude, global, parent, vcs), not `--no-ignore-files`,
  and the last flag for each kind wins. `--no-unicode` and `--no-pcre2-unicode` are one setting, for either engine. So
  `RipgrepSettings` lost `NoIgnore` and `NoPcre2Unicode`.
- Compared with rg 16.0.0 on Windows: 2,577 command lines, no difference in exit code, standard output or standard error. They are every
  ordered pair of `--no-ignore`, `--ignore`, their twelve single-kind forms, `-u`, `-uu`, `-uuu`, `--hidden`, `--no-hidden`, `--binary` and
  `--no-binary`, on the command line and split between the config file and it; each alone with `--no-config` on either side; 800 random
  runs of three to six of them; and the four Unicode flags, alone, in pairs and split, over six patterns with the default engine, `-P` and
  `--engine auto`.
- The `complete-nushell` text is the pinned Windows binary's, 9,573 bytes with line feeds only, so the asset has no U+240D. ripgrep's MIT
  licence, recorded in Documentation/Product/Upstreams/Ripgrep.md, covers it as it does the other texts.
- `touches` was widened to the differential cases and KnownDifferences.txt, which listed these differences under this task.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 8982fe8f 2b161295 e030808b db405df1.
- 2026-12-23: Doing -> Done. The last ignore or Unicode flag wins as in rg 16.0.0, and --generate complete-nushell prints its text; 2,577 command lines compared without a difference.

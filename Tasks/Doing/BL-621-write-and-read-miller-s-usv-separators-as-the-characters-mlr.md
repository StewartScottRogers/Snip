---
id: BL-621
title: Write and read Miller's USV separators as the characters mlr uses
priority: High
assignee: Claude
pipeline: port
depends-on: [BL-422]
touches: [Original/Miller/Snip.Miller.Formats.UnitLibrary/Abstractions/SeparatorNames.cs, Original/Miller/Snip.Miller.Formats.UnitTests/Abstractions/SeparatorNamesTests.cs, Conformance/Miller/Snip.Conformance.Miller.IntegrationTests/MillerUsvAsvDifferentialTests.cs]
requirement: none
created: 2026-12-22
completed:
---
# BL-621 — Write and read Miller's USV separators as the characters mlr uses

## Goal

`snip data --iusv`, `--ousv` and `--usv` read and write U+241F and U+241E as mlr 6.24.0 does.

## Context

Found in BL-422. ASV already matches mlr. USV does not: `--icsv --ousv cat` writes the three bytes of U+241F as three characters (`C3 A2 C2 90 C2 9F` instead of `E2 90 9F`), and `--iusv` finds no separators in a real USV file, both with exit 0, so the output is wrong without a word. The flags set the separator to `\xe2\x90\x9f` (`MillerSeparatorNames.UsvFs`), and `SeparatorNames.Resolve` turns each `\xNN` into one character. Go makes bytes, so a run of `\xNN` of 0x80 and above must be read together as UTF-8. The same holds for a user's `--ifs '\xe2\x90\x9f'`. Measure a run that is not valid UTF-8 (`\xff`). Input can go through standard input, so no fixture is needed.

## Acceptance criteria

- [ ] `--icsv --ousv`, `--iusv --ojson`, `--usv`, `--usvlite`, `--iusv --implicit-csv-header --ocsv` and `--ijson --ousv` match mlr 6.24.0 in `MillerUsvAsvDifferentialTests`, and so do the same with `asv`.
- [ ] `--ifs '\xe2\x90\x9f'` and `--ofs '\xe2\x90\x9f'` match mlr there.
- [ ] A unit test pins what `SeparatorNames.Resolve` gives for `\x1f`, `\xe2\x90\x9f` and `\xff`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Formats.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-22: Created.
- 2026-12-22: Backlog -> Doing. Criteria at claim: be3cfb2c 88166508 105951b5 960668a0.

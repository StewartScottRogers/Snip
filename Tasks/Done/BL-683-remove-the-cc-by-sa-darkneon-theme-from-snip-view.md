---
id: BL-683
title: Remove the CC BY-SA DarkNeon theme from snip view
priority: High
assignee: Claude
pipeline: port
depends-on: []
touches: [Original/Bat/Snip.Bat.Themes.UnitLibrary, Original/Bat/Snip.Bat.Themes.UnitTests, THIRD-PARTY-NOTICES.txt, Documentation/Product/Upstreams/Bat.md, Original/Bat/Snip.Bat.UnitTests/BatCommandColourTests.cs, Original/Bat/Snip.Bat.UnitTests/BatCommandInformationTests.cs, Conformance/Bat/Snip.Conformance.Bat.IntegrationTests, Conformance/Harness/Snip.Conformance.UnitTests/KnownDifferences.txt, Documentation/Planning/Decisions]
requirement: none
created: 2026-12-23
completed: 2026-12-23
---
# BL-683 — Remove the CC BY-SA DarkNeon theme from snip view

## Goal

Snip ships no CC BY-SA 3.0 theme: DarkNeon is gone from `snip view`, and asking for it behaves as asking for any theme that does not exist.

## Context

DarkNeon is the one bundled bat theme under a share-alike licence (`Bat.md`, ADR-0048, BL-614). Stewart decided on 2026-12-23 to remove it (BL-642). Remove the theme's data, its entry in `Acknowledgements.txt` and its notice; `--list-themes` then has one theme fewer than bat's, which is a chosen difference from ADR-0002. Check for the theme in every form it may be embedded in (compiled, compressed or generated), in the script that builds the assets, so that a rebuild does not bring it back, and in the build output of the packages.

## Acceptance criteria

- [x] No file in the repository or in a published `snip` holds the theme's data; the asset build leaves it out, and a unit test pins that.
- [x] `snip view --theme=DarkNeon` and `BAT_THEME=DarkNeon` warn and fall back as for an unknown theme, and `--list-themes` leaves it out, pinned by unit tests.
- [x] An ADR, `Bat.md` and `KnownDifferences.txt` record the difference, and `THIRD-PARTY-NOTICES.txt` and `Acknowledgements.txt` no longer list the theme.
- [x] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 passes every gate for each library changed.

## Notes

**What changed.** Deleting the theme's file is enough: the project embeds every `Assets/Themes/*.tmTheme`, and nothing else held the theme. No script builds these assets (ADR-0056: a refresh is made by hand), so a unit test over the embedded resources guards against its return. No production C# changed: `EmbeddedThemes.Resolve` already answers an unknown name as bat does.

**Measured with bat 0.27.0** for `--theme`, `--theme-dark`, `--theme-light`, their variables and a config file: the table is in ADR-0271. `BatThemeDifferentialTests` runs snip against bat over the same routes.

**`touches` widened** to the tests that pinned bat's 27 themes (`Snip.Bat.UnitTests`, the pager differential test), the new differential test, `KnownDifferences.txt` and the ADRs. No other task in Doing named them.

**Checked.** The three packages, packed locally, and a published `snip` (built without AOT) hold neither the theme's name nor its repository's; the same scan finds Dracula. The bat differential tests pass on Windows.

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Doing. Criteria at claim: 6aa6fd7e 1df55eac 562d2fb9 45a3a303.
- 2026-12-23: Doing -> Done. snip view no longer ships DarkNeon and answers its name as bat answers an unknown theme

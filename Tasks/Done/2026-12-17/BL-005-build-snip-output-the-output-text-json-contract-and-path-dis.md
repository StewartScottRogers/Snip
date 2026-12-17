---
id: BL-005
title: Build Snip.Output: the --output text|json contract and path display
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Snip.Output.UnitLibrary, Snip.Output.UnitTests]
requirement: none
created: 2026-12-16
completed: 2026-12-16
---
# BL-005 — Build Snip.Output: the --output text|json contract and path display

## Goal

Snip.Output gives every port one way to write text or JSON results, colours, and paths.

## Context

System.Text.Json with source generation (AOT). Upstream-exact output stays the default (ADR-0002); JSON is an extension where the upstream has none.

## Acceptance criteria

- [x] Writers for text and JSON lines, colour on/off decision from options and environment (NO_COLOR, terminal detection injected).
- [x] Path display matches fd's rules for relative paths and separators on Windows and Unix.
- [x] Measure-CodeQuality.ps1 passes.

## Notes

- Done directly rather than through the full /feature agent stages: a small, self-contained library with no seams outside itself, and the run's budget favoured doing it inline.
- Measured fd 10.5.2 on Windows: `--color always` colours even with NO_COLOR=1; piped auto output is plain; path joins and `./` stripping as ADR-0017 records. `--color auto` on a real terminal cannot be measured from a lane; NO_COLOR set to any value (even empty) turns auto colour off, per fd's documented `var_os` check (ADR-0021).
- Added: OutputFormatOption, ColorChoiceOption, ColorDecision (environment and terminal check injected), TextLineWriter (newline or NUL), JsonLineWriter (Utf8JsonWriter or source-generated JsonTypeInfo, AOT-safe), PathDisplay + PathDisplaySettings (native separator passed in, so the Windows and Unix answers are pinned on every platform). ADR-0021.
- Measure-CodeQuality.ps1 -Library Snip.Output.UnitLibrary: 100% line, 100% branch, 0 failing members, worst CRAP 10. Fast tests green; the tests are pure text, so they are platform-neutral.

## Log

- 2026-12-16: Created at repository setup.
- 2026-12-16: Backlog -> Doing. Criteria at claim: 37816ed1 9301e998 c73dfc7b.
- 2026-12-16: Doing -> Backlog. Returned from Doing at shift start: no lane held it and no work for it exists anywhere (no uncommitted work, no parked branch, no lane branch ahead of the shift branch).
- 2026-12-16: Backlog -> Doing. Criteria at claim: 37816ed1 9301e998 c73dfc7b.
- 2026-12-16: Doing -> Done. Snip.Output gives ports text and JSON line writers, --output/--color parsing, an injected colour decision and fd's path display

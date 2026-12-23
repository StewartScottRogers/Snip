---
id: BL-654
title: Report the second mistake after a commented YAML sequence entry, as mlr does
priority: Low
assignee: Claude
pipeline: port
depends-on: [BL-624]
touches: [Original/Miller/Snip.Miller.Yaml.UnitLibrary, Original/Miller/Snip.Miller.Yaml.UnitTests]
requirement: none
created: 2026-12-23
completed:
---
# BL-654 — Report the second mistake after a commented YAML sequence entry, as mlr does

## Goal

With a comment above a sequence entry, `Snip.Miller.Yaml` reports the same one of two mistakes as mlr 6.24.0.

## Context

The text is `# c`, `- ? >"C:\d?`, `ir: x"` on three lines. mlr prints `yaml: line 3: found unknown escape character` and the port `yaml: line 3: did not find expected comment or line break`; the line number counts a further comment line above. In `parserc.go`, `yaml_parser_split_stem_comment` drops the error of the token it looks at, and scanning goes on. It does so only when a head comment waits, so the port must know which comments the library counts as head comments (`yaml_parser_scan_comments`, `yaml_parser_unfold_comments`), in time in line with the text's length. Seen once in 11,500 random texts.

## Acceptance criteria

- [ ] A unit test gives the message the pinned mlr prints for the text in Context.
- [ ] The tests in `YamlLimitTests` still pass, and one more covers many comments of different indentation.
- [ ] The known difference is gone from the library's `CLAUDE.md`.
- [ ] dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Miller.Yaml.UnitLibrary passes every gate.

## Notes

## Log

- 2026-12-23: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.

---
id: BL-564
title: Drop a gitignore negation that negates nothing in snip list --code as eza does
priority: Low
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Eza/Snip.Eza.Code.UnitLibrary/Walking, Original/Eza/Snip.Eza.Code.UnitTests/Walking]
requirement: none
created: 2026-12-22
completed: 2026-12-24
---
# BL-564 — Drop a gitignore negation that negates nothing in snip list --code as eza does

## Goal

snip list --code, started inside an ignored directory, ignores a `!name` line that no earlier pattern matches, as eza 0.23.5 does.

## Context

Found in BL-287 (ADR-0201, known limits). With `sub` then `!deep` in the top `.gitignore`, `eza --code sub` counts nothing on Windows; snip counts `sub/deep`. Measured there: a negation without a wildcard has no effect unless an earlier pattern matches its name (`deep`, `de*`, `d?ep`, `deep/`, `/deep`, `sub/deep` and `**/deep` do; `sub`, `zz*` and `xd*` do not; a later `deep` does not help), while `!*.go`, `!s*` and `!**/d.go` always apply. It shows only when the walk starts below an ignored directory. The Linux build was not measured for this. eza is EUPL-1.2 (Documentation/Product/Upstreams/Eza.md): never read its source.

## Acceptance criteria

- [x] The difference is a line in `KnownDifferences.txt`, as ADR-0395 asks in place of a task.

## Notes

Closed by BL-928 without building it, by the rule of ADR-0395: only a count started inside an ignored directory, with a negation of nothing, shows it. The difference in the Goal and Context is still there.

The criteria before that, none of them ticked:

- Unit tests in GitIgnoredPathsTests pin the measured cases above for the Windows answer, and the Linux build's measured answer for the Unix one.
- dotnet build is clean, the fast tests are green and Measure-CodeQuality.ps1 -Library Snip.Eza.Code.UnitLibrary passes every gate.

## Log

- 2026-12-22: Created.
- 2026-12-23: Backlog -> Deferred. Low priority, set aside on Stewart's decision so that High and Normal work comes first. Revisit when no High or Normal task is ready.
- 2026-12-24: Deferred -> Backlog. Sorted by the rule of ADR-0395 (BL-928).
- 2026-12-24: Backlog -> Doing. Criteria at claim: e17bd6dc.
- 2026-12-24: Doing -> Done. Not built: noted in KnownDifferences.txt by the rule of ADR-0395 (BL-928): only a count started inside an ignored directory, with a negation of nothing, shows it.

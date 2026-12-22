---
id: BL-377
title: Check every fzf action has a handler in Snip.Fzf.Actions
priority: Normal
assignee: Claude
pipeline: feature
depends-on: [BL-370, BL-371, BL-372, BL-373, BL-374, BL-375, BL-376, BL-429]
touches: [Original/Fzf/Snip.Fzf.Actions.UnitTests/Coverage]
model: sonnet
requirement: none
created: 2026-12-18
completed: 2026-12-21
---
# BL-377 — Check every fzf action has a handler in Snip.Fzf.Actions

## Goal

A test enumerates every action name fzf 0.76.0 accepts and proves each is either registered with a handler or listed, with a reason, as not supported by snip.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); the authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Each action is one file in the group's folder, found through the group's `IFzfActionGroup` class (BL-369); the group defines its own service interfaces in its folder, which the Finder implements. `FzfBindingChecks` in Snip.Fzf.Options holds the accepted action names. Add `Snip.Fzf.Actions.UnitTests/Coverage/ActionCoverageTests.cs`; the only unsupported names permitted are the `--listen`-only ones, if any, named in ADR-0161. If a name has no handler, file a task for it (do not widen this one).

## Acceptance criteria

- [x] `ActionCoverageTests` fails when an action name in `FzfBindingChecks` has neither a registered handler nor an entry in the test's documented unsupported list, and passes on the current tree.
- [x] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: no I/O in this task; child processes only through `IFzfProcessRunner` (BL-357) and `FzfPlaceholderExpander` (BL-358) where an action runs a command.

2026-12-21: every accepted name has a handler, so the unsupported list is empty (fzf 0.76.0 has no
`--listen`-only action). The names are read by reflection from `FzfBindingChecks`, and `wait` counts as
handled because a dispatcher with no handlers runs it. A probe name added to `FzfBindingChecks` made the
test fail. No follow-up filed: `sigstop` (BL-428) is not a `--bind` name, so it is outside this check.

## Log

- 2026-12-18: Created.
- 2026-12-21: Backlog -> Doing. Criteria at claim: f3eb8ce6 0f01df1d.
- 2026-12-21: Doing -> Done. ActionCoverageTests proves every --bind action name fzf 0.76.0 accepts has a handler; none is unsupported

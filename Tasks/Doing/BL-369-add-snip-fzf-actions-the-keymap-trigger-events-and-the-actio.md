---
id: BL-369
title: Add Snip.Fzf.Actions: the keymap, trigger events and the action contract
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-392, BL-354, BL-356]
touches: [Snip.slnx, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Snip.Fzf.Actions.UnitLibrary.csproj, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/CLAUDE.md, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitLibrary/Registry, Original/Fzf/Snip.Fzf.Actions.UnitTests/Snip.Fzf.Actions.UnitTests.csproj, Original/Fzf/Snip.Fzf.Actions.UnitTests/Keymap, Original/Fzf/Snip.Fzf.Actions.UnitTests/Registry]
requirement: none
created: 2026-12-18
completed:
---
# BL-369 — Add Snip.Fzf.Actions: the keymap, trigger events and the action contract

## Goal

`Original/Fzf/Snip.Fzf.Actions.UnitLibrary` exists with `FzfKeymap` (fzf's default bindings overlaid by `--bind` and `--expect`), the dispatch of a key or event to its action list, and the contract each action implements, so every action group is a set of files added beside it.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 (src/terminal.go, `parseKeymap`, `defaultKeymap`, the `actionType` list) may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002); measure unclear actions on a pseudo-terminal (ADR-0161). The authoritative action list is the table in Snip.Fzf.Options' `FzfBindingChecks` and `fzf --man` "AVAILABLE ACTIONS" at 0.76.0. Add the projects with `.claude/skills/new-project/SKILL.md` (references Snip.Fzf.Options, Session and Process). Define: `IFzfAction` (name, execute against an `FzfActionContext`), `FzfActionContext` as a typed service bag (`context.Get<IFzfQueryService>()`; each action group defines its own small service interface in its own folder and the Finder implements them, so no group edits a shared interface), `FzfActionRegistry` filled from per-group tables (each group is a public sealed class implementing `IFzfActionGroup` with a `Register(FzfActionRegistry)` method, found by reflection over the assembly, so there is no shared list to edit), the typed action list with arguments from BL-392, the default keymap of fzf 0.76.0 (every default key from `defaultKeymap`, with the `--no-mouse` and `--multi` differences, measured), `--expect` keys (accept and print the key), `any-key`, the `+` chains, `rebind`/`unbind`/`toggle-bind` as keymap operations (the actions themselves are BL-375's, the operations here), event triggers (`start`, `load`, `focus`, `change`, `result`, `resize`, `one`, `zero`, `backward-eof`, `jump`, `multi`, `click-header`, ...) and `every(N)` timers, and fzf's rule that an action's change triggers later events without infinite loops (`transform`'s `trigger`). An unknown action name is an error already caught by the options.

## Acceptance criteria

- [ ] Tests in `Snip.Fzf.Actions.UnitTests/Keymap` pin the default keymap for every key in fzf 0.76.0's table, `--bind` overriding a default, a `+` chain running in order, `--expect`, `unbind` of a default, event dispatch order (`start` once, `change` per query change) and the loop guard.
- [ ] A test discovers a fake `IFzfActionGroup` type and dispatches to it; `FzfActionContext.Get` of an unregistered service reports a clear error.
- [ ] `dotnet build Snip.Fzf.Actions.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Actions.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Actions.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Collections.Frozen` / `Dictionary` for the registry; no I/O. Each action is its own file in the group's folder and is found by reflection through its group class, so tasks for other groups never edit the same file (root CLAUDE.md, "Parallelism").

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 2ffc352e 28cdf987 0f01df1d.

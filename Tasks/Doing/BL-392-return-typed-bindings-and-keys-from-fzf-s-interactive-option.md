---
id: BL-392
title: Return typed bindings and keys from fzf's interactive option checks
priority: High
assignee: Claude
pipeline: feature
depends-on: [BL-389]
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfBindingChecks.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/FzfKeyNames.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Binding, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/BindingTypedTests.cs]
requirement: none
created: 2026-12-18
completed:
---
# BL-392 — Return typed bindings and keys from fzf's interactive option checks

## Goal

`FzfBindings.From(options)` returns every `--bind` and `--expect` entry as typed key chords or events with typed action lists, so the Actions part never parses a binding string.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfBindingChecks.cs` translates `parseKeymap`, `maskActionContents` and `parseActionList`, and `FzfKeyNames.cs` `parseKeyChords`; they validate only. Return: for each binding, its trigger (a key chord, `any-key`, `every(N)`, or an event such as `start`, `load`, `focus`, `change`, `result`, `resize`, `one`, `zero`, `backward-eof`, `jump`, `click-header`, `multi`, `inactive-input`) and its action list as (action name, argument text, `isExecuteAction` form) records in order, with action names kept as strings: the catalogue of what each action does is the Actions part's. Resolve repeated bindings of one trigger as fzf does (later wins; `bind`-time `+` appends to the existing list). Types go in `Typed/`.

## Acceptance criteria

- [ ] `Typed/BindingTypedTests.cs` pins: `ctrl-a:beginning-of-line+kill-line`, `enter:execute(echo {})+abort`, `alt-j,alt-k:down`, `change:first`, `start:reload(ls)` with a paren-in-argument case, `any-key:ignore`, `every(200):refresh-preview`, and a trigger bound twice.
- [ ] `--expect=ctrl-a,alt-b` gives the two chords in order.
- [ ] No existing Options test changes its expectation.
- [ ] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3413febc 93581d09 35803a1c 53074091.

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
completed: 2026-12-18
---
# BL-392 — Return typed bindings and keys from fzf's interactive option checks

## Goal

`FzfBindings.From(options)` returns every `--bind` and `--expect` entry as typed key chords or events with typed action lists, so the Actions part never parses a binding string.

## Context

Part of the interactive finder plan (ADR-0161, Documentation/Product/Upstreams/Fzf.md "Interactive finder"). fzf is MIT (ADR-0003), so its Go source at v0.76.0 may be translated; the pinned fzf 0.76.0 decides behaviour (ADR-0002). `FzfBindingChecks.cs` translates `parseKeymap`, `maskActionContents` and `parseActionList`, and `FzfKeyNames.cs` `parseKeyChords`; they validate only. Return: for each binding, its trigger (a key chord, `any-key`, `every(N)`, or an event such as `start`, `load`, `focus`, `change`, `result`, `resize`, `one`, `zero`, `backward-eof`, `jump`, `click-header`, `multi`, `inactive-input`) and its action list as (action name, argument text, `isExecuteAction` form) records in order, with action names kept as strings: the catalogue of what each action does is the Actions part's. Resolve repeated bindings of one trigger as fzf does (later wins; `bind`-time `+` appends to the existing list). Types go in `Typed/`.

## Acceptance criteria

- [x] `Typed/BindingTypedTests.cs` pins: `ctrl-a:beginning-of-line+kill-line`, `enter:execute(echo {})+abort`, `alt-j,alt-k:down`, `change:first`, `start:reload(ls)` with a paren-in-argument case, `any-key:ignore`, `every(200):refresh-preview`, and a trigger bound twice.
- [x] `--expect=ctrl-a,alt-b` gives the two chords in order.
- [x] No existing Options test changes its expectation.
- [x] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

BCL survey: `System.Text.RegularExpressions` is not needed; the grammars are the existing checks in this library, which already translate fzf's own parsers. Return typed records from them rather than parse a second time.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: 3413febc 93581d09 35803a1c 53074091.
- 2026-12-18: Delivered. `FzfBindings.From(options)` (Typed/Binding) returns the keymap as `FzfBinding(FzfBindingTrigger, FzfBoundAction[])` in first-bound order and `--expect` as triggers in order, each once. `FzfBindingChecks.ParseBinding` now returns the entries its check parses (CheckBinding calls it), and `FzfKeyNames.Trigger` turns a checked key name into fzf's event, with one spelling per event (from fzf 0.76.0's `parseKeyChords` and `tui.EventType`: `ctrl-m`/`return` are `enter`, `ctrl-i` is `tab`, `alt-enter` is `ctrl-alt-m`, `btab` is `shift-tab`, `every(N)` keyed by rounded milliseconds; `ctrl-h` and `ctrl-alt-h` are `ctrl-backspace`/`ctrl-alt-backspace` except on Windows, as fzf's `util.IsWindows()`). Options does not reference Snip.Fzf.Terminal (no csproj in touches; ADR-0161 gives Options no references), so triggers carry their spelling and the Actions part maps them to `FzfKey`. Measured on the pinned fzf 0.76.0 (Windows): `any-key` and `inactive-input` are not keys in 0.76.0 (`unsupported key: any-key`, exit 2), so the test pins that rejection and no any-key trigger exists; `every(200)`, `start:reload(ls (a)b)+first`, `ctrl-a:+abort`, `alt-::abort`, `ctrl-e:EXECUTE:vim {}+x,y` are accepted; error texts for `ctrl-a:nope`, `ctrl-a:up+`, `ctrl-a:put`, `ctrl-a` match. 90 new tests; Options 371 tests green, Measure-CodeQuality 100% line and branch, 0 failing members.
- 2026-12-18: Doing -> Done. FzfBindings.From returns typed --bind triggers and action lists and --expect chords from the existing checks

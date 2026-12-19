---
id: BL-409
title: Expose fzf key-list parsing and --expect spellings from Snip.Fzf.Options
priority: High
assignee: Claude
pipeline: feature
depends-on: []
touches: [Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Binding/FzfKeyList.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Binding/FzfExpectedKey.cs, Original/Fzf/Snip.Fzf.Options.UnitLibrary/Typed/Binding/FzfBindings.cs, Original/Fzf/Snip.Fzf.Options.UnitTests/Typed/KeyListTypedTests.cs]
requirement: none
created: 2026-12-18
completed: 2026-12-18
---
# BL-409 — Expose fzf key-list parsing and --expect spellings from Snip.Fzf.Options

## Goal

Snip.Fzf.Options gives the Actions part a public `FzfKeyList.Parse(keys)` that turns the `KEYS` argument of `unbind`, `rebind`, `toggle-bind` and `trigger` into `FzfBindingTrigger`s, and gives each `--expect` key with the spelling fzf prints for it.

## Context

Found by BL-369 (ADR-0165). `FzfKeyNames.ParseKeyChords` and `FzfKeyNames.Trigger` are internal, so Snip.Fzf.Actions cannot turn an action's `KEYS` argument into triggers for `FzfKeymap.Unbind`/`Rebind`/`ToggleBind` and `FzfActionDispatcher.TriggerAsync` without translating the grammar twice. fzf 0.76.0's `parseKeyChords` (`src/options.go`) maps each event to the key as written, and `--expect` prints that spelling: measured on the pinned fzf 0.76.0 (Linux, WSL, `script`, 2026-12-18), `--expect=RETURN` then Enter prints `RETURN` then the item, `--expect=ctrl-m,ctrl-x` then Enter prints `ctrl-m`. `FzfBindings.Expect` carries only the normalized trigger. A later `--expect` of the same event replaces the spelling (`maps.Copy`). Needed by BL-373 (`trigger`) and BL-375 (`rebind`, `unbind`, `toggle-bind`) and by the finder's output (BL-378).

## Acceptance criteria

- [x] `Typed/KeyListTypedTests.cs` pins `FzfKeyList.Parse("ctrl-a,alt-,,enter")` giving the triggers in order, and the error texts of an empty list and an unknown key matching `FzfKeyNames`' checks.
- [x] `FzfBindings` gives each `--expect` key's trigger with its written spelling; tests pin `--expect=RETURN` spelling `RETURN` and `--expect=ctrl-m --expect=return` spelling `return`.
- [x] No existing Options test changes its expectation.
- [x] `dotnet build Snip.Fzf.Options.UnitLibrary -warnaserror` is clean, `dotnet test Snip.Fzf.Options.UnitTests --filter TestCategory!=Integration` is green, and `Measure-CodeQuality.ps1 -Library Snip.Fzf.Options.UnitLibrary` passes every gate.

## Notes

Reuse `FzfKeyNames`; do not parse a second time.

- Delivered: `FzfKeyList.Parse(keys)` (public; internal `Parse(keys, isWindows)` for tests) runs `FzfKeyNames.ParseKeyChords` then `FzfKeyNames.Trigger`, and throws `FormatException` with fzf's text (`key names required`, `unsupported key: KEY`), since `FzfOptionsException` is internal. `FzfBindings.ExpectedKeys` (an init property, so `new FzfBindings(bindings, expect)` in Actions still compiles) gives each `--expect` trigger in `Expect`'s order with its last written spelling (`FzfExpectedKey`).
- Measured on pinned fzf 0.76.0 (WSL, `script`): `--expect=ctrl-m --expect=return` prints `return`; `--expect=return,ctrl-m` prints `ctrl-m` (the last spelling wins inside one value too); `--expect=ALT-,` prints `ALT-,`. fzf.exe: `--expect=` gives `key names required`, `--expect=nope` gives `unsupported key: nope`, exit 2; `trigger()` is accepted at parse time.

## Log

- 2026-12-18: Created.
- 2026-12-18: Backlog -> Doing. Criteria at claim: fdc60ace 287badbd 35803a1c 53074091.
- 2026-12-18: Doing -> Done. FzfKeyList.Parse gives an action's KEYS as triggers and FzfBindings.ExpectedKeys gives each --expect key's printed spelling

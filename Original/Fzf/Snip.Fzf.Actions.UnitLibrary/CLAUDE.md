# Snip.Fzf.Actions.UnitLibrary

The keymap, trigger events and action catalogue of fzf's interactive finder (ADR-0161, ADR-0165): which
actions a key, event or timer runs, and the contract every action implements. Part of the fzf port behind
`snip fuzzy`.

Follow the root CLAUDE.md. Keep this project's own rules here, at most 8,192 characters.

## Licence

Translated from fzf 0.76.0 (MIT, Copyright (c) 2013-2026 Junegunn Choi): `defaultKeymap` and the event loop
in `src/terminal.go`, the keymap merge in `postProcessOptions` in `src/options.go`. The pinned fzf 0.76.0
decides behaviour; measure on a pseudo-terminal (WSL, `script`) before pinning.

## References

Snip.Fzf.Options (typed `--bind`/`--expect`), Snip.Fzf.Terminal (`FzfKeyEvent`), Snip.Fzf.Session and
Snip.Fzf.Process (for the action groups). Never another upstream (ADR-0004).

## Layout - one folder per task, so lanes work side by side

- `Registry/` (BL-369): `IFzfAction`, `FzfActionResult`, `IFzfActionGroup`, `FzfActionGroupAttribute<TGroup>`,
  `FzfActionRegistry`, `FzfActionContext`.
- `Keymap/` (BL-369): `FzfDefaultKeymap`, `FzfKeymap`, `FzfKeymapSettings`, `FzfKeyTriggers`,
  `FzfTriggerEvents`, `FzfInternalActionNames`, `FzfActionDispatcher`, `IFzfDispatchState`.
- Action groups: `Movement/` (BL-370), `Editing/` (BL-371), `Selection/` (BL-372), `Transform/` (BL-373),
  `Commands/` and `Preview/` (BL-374), `Display/`, `Binding/`, `History/` (BL-375), `Mouse/` (BL-376).
  `Registry/` and `Keymap/` are the stable base: add to them only as their own task.

## Adding an action group

1. A public sealed class implementing `IFzfActionGroup`, with a parameterless constructor, in the group's
   folder; its `Register` calls `registry.Add(new SomeAction())` once per action.
2. In that same file, one line: `[assembly: FzfActionGroup<TheGroup>]`. `FzfActionRegistry.BuiltIn()` finds it;
   no shared list exists. Never scan types or use `Activator` (native AOT, ADR-0165).
3. One file per action, implementing `IFzfAction`; `Name` is the `--bind` name. fzf's unnamed default actions
   use `FzfInternalActionNames` (`multi-toggle-down`, `multi-toggle-up`, `click`, `sigstop`).
4. Services the group needs are interfaces in its own folder, asked for with `context.Get<T>()`; the finder
   provides them. `context.Get<FzfKeymap>()` and `context.Get<FzfActionDispatcher>()` are always there.
5. Return `FzfActionResult.Stop` where fzf's `doAction` returns false (accept, abort and the like). Actions
   that delete backward on an empty query call `dispatcher.RequestBackwardEof()`; `trigger` calls
   `dispatcher.TriggerAsync`, which carries the loop guard.

## Keymap rules (measured on fzf 0.76.0, 2026-12-18)

- `--bind` replaces a key's default; a leading `+` appends only to earlier `--bind` entries of the key
  (`ctrl-k:+accept` accepts without moving up). `ctrl-k:` binds the key to nothing.
- An `--expect` key wins over any binding and default; the dispatcher reports `ExpectedKey` and runs nothing.
- An unbound or empty-bound character key types itself through `put(<character>)`.
- `change` runs once per round whose query changed; `start` is raised once by the finder; events queued
  together (`start`, `load`, `result`, `focus`) run as one list, in order.
- `tab`/`shift-tab` do nothing without `--multi`: the keymap is the same, the action checks. `--no-mouse`
  changes the terminal, not the keymap. `ctrl-z` has no default on Windows.
- fzf 0.76.0 has no `any-key` and no `inactive-input` trigger.

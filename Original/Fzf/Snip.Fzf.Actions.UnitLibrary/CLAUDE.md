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
Snip.Fzf.Process (for the action groups), Snip.Fzf.Render (`FzfScreenLayout`, for `Mouse/`) and Snip.Fzf.Query's
tokenizer (for the clicked word). Never another upstream (ADR-0004).

## Layout - one folder per task, so lanes work side by side

- `Registry/` (BL-369): `IFzfAction`, `FzfActionResult`, `IFzfActionGroup`, `FzfActionGroupAttribute<TGroup>`,
  `FzfActionRegistry`, `FzfActionContext`.
- `Keymap/` (BL-369): `FzfDefaultKeymap`, `FzfKeymap`, `FzfKeymapSettings`, `FzfKeyTriggers`,
  `FzfTriggerEvents`, `FzfInternalActionNames`, `FzfActionDispatcher`, `IFzfDispatchState`, `FzfWait`.
- Action groups: `Movement/` (BL-370), `Editing/` (BL-371), `Selection/` (BL-372), `Transform/` (BL-373),
  `Commands/` and `Preview/` (BL-374), `Display/`, `Binding/`, `History/` (BL-375), `Mouse/` (BL-376),
  `Suspend/` (BL-428).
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

## Mouse (measured on fzf 0.76.0, 2026-12-21)

- `FzfMouseHandler.HandleAsync` is fzf's `actMouse`: the finder calls it for every `FzfMouseEvent`, the row counted
  from the finder's top. It moves the cursors, scroll bars and preview border, then dispatches what the event is bound
  to. It times double clicks itself (500 ms, injected `TimeProvider`) and does not read `FzfMouseEvent.IsDoubleClick`.
- The finder provides `IFzfMouseScreen`, `IFzfMousePreview` and `FzfSectionClicks`, and constrains the list after each
  event as after a key. `FzfClickedWords` gives `FZF_CLICK_HEADER_WORD`, `FZF_CLICK_HEADER_NTH` and `FZF_CLICK_FOOTER_WORD`.
- Quirks kept: the middle button is `right-click`; Ctrl and Alt count as Shift; a click on a `--gap` line goes to the
  first item; of the mouse names only `double-click` works with `--expect`, and then anywhere on the screen.

## Keymap rules (measured on fzf 0.76.0, 2026-12-18)

- `--bind` replaces a key's default; a leading `+` appends only to earlier `--bind` entries of the key
  (`ctrl-k:+accept` accepts without moving up). `ctrl-k:` binds the key to nothing.
- An `--expect` key wins over any binding and default; the dispatcher reports `ExpectedKey` and runs nothing.
- An unbound or empty-bound character key types itself through `put(<character>)`.
- After a round's actions, before `change`, the dispatcher calls `IFzfDispatchState.TruncateQuery` (BL-413).
- `change` runs once per round whose query changed; `start` is raised once by the finder; events queued
  together (`start`, `load`, `result`, `focus`) run as one list, in order.
- `tab`/`shift-tab` do nothing without `--multi`: the keymap is the same, the action checks. `--no-mouse`
  changes the terminal, not the keymap. `ctrl-z` has no default on Windows.
- fzf 0.76.0 has no `any-key` and no `inactive-input` trigger.

## Actions held back (measured on fzf 0.76.0, 2026-12-21)

- `FzfActionDispatcher.LastActionName` is `FZF_ACTION`; `FzfExportedActionName` has the names that differ from `--bind`'s.
- `FzfActionDispatcher` checks these states around every action, so no action checks them itself. The finder must
  implement every member of `IFzfDispatchState`; the defaults hold nothing back.
- During a tracked reload (`IsTrackBlocked`) only `toggle-track`, `toggle-track-current` and `untrack-current` run;
  `abort` and `cancel` only end the wait, and the rest of their list runs. An `--expect` key still ends the finder.
- With the input section hidden (`IsInputHidden`) the query is put back after each action, not after the list, and
  `backward-eof` is not raised: `show-input+change-query(x)+hide-input` changes a hidden query.
- A finished `bg-transform` goes through `DispatchBackgroundResultAsync`, whose actions a tracked reload does not hold back.
- `wait` is run by the dispatcher and is not in the registry. With a search due it holds back the rest of its list, and of
  the lists around it; until the search is over other actions, mouse events and `--expect` keys are dropped, and `abort` and
  `cancel` only end the wait and discard what it held back.
- For `wait` the finder implements `IsSearchPending`, calls `ReportSearchFinished()` for the final result of the last
  search asked for (ADR-0325; when that returns true, also `DispatchHeldBackActionsAsync`), and does not call `FzfMouseHandler` while
  `IsWaitingForSearch` (from fzf's source, not measured).

## Commands and Preview (measured on fzf 0.76.0 under tmux, 2026-12-21)

- An action expands its command and hands a request to `IFzfCommandRequests` or, through `FzfPreviewWindow`, to
  `IFzfPreviewCommands`. A command that is not `IsRunnable` (no match, only `{}`-like placeholders) runs nothing:
  `become` then goes on with the list, `reload` still forgets the last `[Command failed: ...]`, `refresh-preview` empties
  the preview.
- What the finder connects to each command:

  | Action | stdin | stdout | stderr |
  |---|---|---|---|
  | `execute`, `execute-multi` | terminal | fzf's own, or the terminal when redirected | the same rule |
  | `execute-silent`, `reload` | null | null (`reload`: the candidates) | null |
  | `become` | terminal | fzf's own, redirected or not | fzf's own |
  | preview | null | the preview's text | joined into it |

- `become`: exit code is the child's (126 and 127 from the shell); a shell that does not exist gives 127 and
  `fzf (become): exec: "SHELL": executable file not found in $PATH`. The query goes to `--history` first; `{f}` files stay.
- The finder makes one `FzfPreviewWindow` and provides it as itself, `IFzfPreviewWindowSwitch` and
  `IFzfMousePreview`. It holds fzf's rules for hiding, forcing, wrapping and thresholds; `FzfPreviewScrolling` of
  Snip.Fzf.Render works out the offsets, `+SCROLL/DENOM` included.
- fzf 0.76.0 has no `toggle-preview-follow` or `toggle-preview-cycle` (`unknown action`, exit 2).
- Kept different: scrolling with `cycle` when every line is a `~N` header line makes fzf panic (integer divide by
  zero, exit 2); here the text stays put.

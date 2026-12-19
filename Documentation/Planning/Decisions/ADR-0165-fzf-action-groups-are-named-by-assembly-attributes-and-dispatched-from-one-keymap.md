# ADR-0165 — fzf's action groups are named by assembly attributes and dispatched from one keymap

- **Status:** Accepted
- **Date:** 2026-12-18
- **Decided by:** Claude under Stewart's delegation (BL-369)

## Context

ADR-0161 has `Snip.Fzf.Actions` find its action groups "by reflection over the assembly", so that BL-370 to
BL-377 each add a folder of actions without a shared list. Every production project is native-AOT compatible
(root CLAUDE.md): `Assembly.GetTypes()` is marked `RequiresUnreferencedCode`, and `Activator.CreateInstance` on
a type found that way is a trimming warning (an error here) and, under native AOT, finds nothing the trimmer
removed. ADR-0157 and ADR-0160 met the same need for csvkit with a partial registry and with module
initializers. fzf 0.76.0's keymap (`defaultKeymap` in `src/terminal.go`, `postProcessOptions` in
`src/options.go`, MIT) and the pinned binary decide how keys, events and the keymap operations behave.

## Decision

1. **A group names itself with one assembly attribute in its own file:**
   `[assembly: FzfActionGroup<MovementActions>]`, where the group is a public sealed class implementing
   `IFzfActionGroup` with a parameterless constructor. `FzfActionRegistry.Discover(assembly)` reads the
   assembly's `FzfActionGroupAttribute`s by reflection and asks each for its group; the generic attribute
   creates the group with `new TGroup()`, so no `Activator`, no type scan and nothing the trimmer can remove.
   This keeps ADR-0161's "found by reflection over the assembly, no shared list" and is AOT-safe. A test
   assembly names a fake group the same way.
2. **An action is `IFzfAction`** (`Name`, `ExecuteAsync(FzfActionContext, FzfBoundAction, CancellationToken)`)
   returning `Continue` or `Stop` (fzf's `doAction` returning false). Actions reach the finder only through
   `FzfActionContext`, a bag of services by type; each group defines its service interfaces in its own folder.
3. **`FzfKeymap.Build(FzfBindings, FzfKeymapSettings)`** starts from fzf's default table, lets each `--bind`
   trigger replace its default (a leading `+` appends only to earlier `--bind` entries: measured,
   `--bind ctrl-k:+accept` makes `ctrl-k` accept without moving up), moves preview-window actions first,
   binds an unbound `double-click` to `enter`'s actions, adds `--history`'s `ctrl-p`/`ctrl-n`, and prepends
   `clear-screen` to `resize` when the renderer raises it. `unbind`, `rebind` and `toggle-bind` are keymap
   operations over the keymap the finder started with. Actions fzf's default keymap uses but `--bind` cannot
   name (`actToggleDown`, `actToggleUp`, `actClick`, `actSigStop`) get the names in `FzfInternalActionNames`.
4. **`FzfActionDispatcher` runs one round of fzf's loop:** an `--expect` key wins over its binding; the
   trigger's actions run in order; an unbound (or empty-bound) character key types itself through `put`; then
   `change` if the query changed, `backward-eof` if an action asked for it and `multi` if the marks changed,
   each once, so a change made by a change action raises no second `change`. `trigger(KEYS)` skips a key whose
   actions are already running through `trigger`, so mutual triggers run once each.

## Consequences

- BL-370 to BL-377 each add a folder with a group class, its one attribute line and one file per action, and
  edit no file of BL-369's.
- The finder provides `IFzfDispatchState` (query and marks version) and each group's services; creating the
  dispatcher provides the keymap and the dispatcher itself.
- `--expect` prints the key as written (`--expect=RETURN` prints `RETURN`, measured), but `FzfBindings.Expect`
  carries only the trigger, and `unbind(KEYS)` and the other key-list actions need a public key-list parser
  from Snip.Fzf.Options; both are filed as a follow-up task.
